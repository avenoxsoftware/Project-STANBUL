using UnityEngine;

namespace Istanbul1
{
    [RequireComponent(typeof(Rigidbody))]
    public class SimpleCarController : MonoBehaviour
    {
        [Header("Tekerlekler: ÖnSol, ÖnSağ, ArkaSol, ArkaSağ")]
        public WheelCollider[] wheels = new WheelCollider[4];
        public Transform[] wheelVisuals = new Transform[4];

        [Header("Sürüş")]
        public float motorTorque = 1500f;        // arka teker başına Nm
        public float brakeTorque = 2800f;
        public float handbrakeTorque = 4500f;
        public float maxSpeedKmh = 170f;
        public float maxReverseKmh = 30f;
        public float lowSpeedSteer = 36f;
        public float highSpeedSteer = 10f;
        public float steerResponse = 110f;       // derece/sn
        public float antiRoll = 9000f;
        public float downforce = 25f;
        [Range(0.2f, 1f)] public float driftGrip = 0.5f;
        public Vector3 centerOfMass = new Vector3(0f, 0.32f, 0.05f);

        [Header("Işıklar")]
        public Light[] headlights;
        public Renderer[] brakeLamps;
        public Material brakeOff, brakeOn;

        Rigidbody body;
        DayNightLighting dayNight;
        float throttle, brake, steer, angle, rearGrip, flippedTime;
        bool handbrake, braking, occupied;
        Vector3 spawn;

        public float SpeedKmh => body.linearVelocity.magnitude * 3.6f;
        public bool Occupied => occupied;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.centerOfMass = centerOfMass;
            spawn = transform.position + Vector3.up * 0.5f;
            rearGrip = wheels[2].sidewaysFriction.stiffness;
            wheels[0].ConfigureVehicleSubsteps(5f, 12, 15);
        }

        void Start() => dayNight = FindAnyObjectByType<DayNightLighting>();

        public void SetOccupied(bool value)
        {
            occupied = value;
            SetInput(0f, 0f, 0f, false);
        }

        public void SetInput(float gas, float brakePedal, float steering, bool hand)
        {
            throttle = gas;
            brake = brakePedal;
            steer = steering;
            handbrake = hand;
        }

        void FixedUpdate()
        {
            float forward = Vector3.Dot(body.linearVelocity, transform.forward) * 3.6f;
            float motor = 0f, stop = 0f;

            if (!occupied) stop = brakeTorque;                                    // park freni
            else if (throttle > 0f)
            {
                if (forward < -2f) stop = brakeTorque;
                else motor = motorTorque * Mathf.Clamp01(1f - forward / maxSpeedKmh);
            }
            else if (brake > 0f)
            {
                if (forward > 2f) stop = brakeTorque;                             // önce fren
                else motor = -motorTorque * 0.6f * Mathf.Clamp01(1f + forward / maxReverseKmh);   // sonra geri
            }
            else stop = 60f;                                                      // motor freni
            braking = occupied && (stop >= brakeTorque || handbrake);

            float limit = Mathf.Lerp(lowSpeedSteer, highSpeedSteer, Mathf.InverseLerp(5f, 110f, Mathf.Abs(forward)));
            angle = Mathf.MoveTowards(angle, steer * limit, steerResponse * Time.fixedDeltaTime);

            for (int i = 0; i < 4; i++)
            {
                bool rear = i >= 2;
                WheelCollider w = wheels[i];
                w.steerAngle = rear ? 0f : angle;
                w.motorTorque = rear && !handbrake ? motor : 0f;
                w.brakeTorque = rear && handbrake ? handbrakeTorque : stop * (rear ? 0.7f : 1f);
                if (rear)
                {
                    WheelFrictionCurve f = w.sidewaysFriction;
                    float wanted = handbrake && occupied ? rearGrip * driftGrip : rearGrip;
                    f.stiffness = Mathf.MoveTowards(f.stiffness, wanted, 3f * Time.fixedDeltaTime);
                    w.sidewaysFriction = f;
                }
            }

            AntiRoll(wheels[0], wheels[1]);
            AntiRoll(wheels[2], wheels[3]);
            body.AddForce(-transform.up * downforce * body.linearVelocity.magnitude);
            RecoverIfNeeded();
        }

        void AntiRoll(WheelCollider left, WheelCollider right)
        {
            bool gl = left.GetGroundHit(out WheelHit hl);
            bool gr = right.GetGroundHit(out WheelHit hr);
            float tl = gl ? (-left.transform.InverseTransformPoint(hl.point).y - left.radius) / left.suspensionDistance : 1f;
            float tr = gr ? (-right.transform.InverseTransformPoint(hr.point).y - right.radius) / right.suspensionDistance : 1f;
            float force = (tl - tr) * antiRoll;
            if (gl) body.AddForceAtPosition(left.transform.up * -force, left.transform.position);
            if (gr) body.AddForceAtPosition(right.transform.up * force, right.transform.position);
        }

        /// Denize düşen veya ters dönen aracı kurtarır
        void RecoverIfNeeded()
        {
            bool fallen = transform.position.y < -4f;
            flippedTime = transform.up.y < 0.3f && SpeedKmh < 5f ? flippedTime + Time.fixedDeltaTime : 0f;
            if (!fallen && flippedTime < 2.5f) return;
            Vector3 p = fallen ? spawn : transform.position + Vector3.up * 1.2f;
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            body.position = p;
            body.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            flippedTime = 0f;
        }

        void Update()
        {
            for (int i = 0; i < 4; i++)
            {
                wheels[i].GetWorldPose(out Vector3 p, out Quaternion q);
                wheelVisuals[i].SetPositionAndRotation(p, q);
            }
            bool lightsOn = occupied && dayNight != null && (dayNight.isNight || dayNight.isRaining);
            for (int i = 0; i < headlights.Length; i++)
                if (headlights[i].enabled != lightsOn) headlights[i].enabled = lightsOn;

            Material m = braking ? brakeOn : brakeOff;
            for (int i = 0; i < brakeLamps.Length; i++)
                if (brakeLamps[i].sharedMaterial != m) brakeLamps[i].sharedMaterial = m;
        }
    }
}
