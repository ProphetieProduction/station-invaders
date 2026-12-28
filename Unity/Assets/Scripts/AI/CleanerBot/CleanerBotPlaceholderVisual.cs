using UnityEngine;

namespace StationInvaders.CleanerBot
{
    /// <summary>
    /// Placeholder look and readable state cues of the magnetic cleaner robot (T-000821).
    /// The 3D model (the cleaner robot model, disc about 0.45 m across, 0.15 m high) is another task:
    /// this builds a plain disc, a front brush, magnets underneath and a status light, without any logo.
    /// The status light colour and blink tell the state; an optional label shows the state name in the test scene.
    /// Sounds are synthesised here (short beeps), no third-party sound.
    /// </summary>
    [RequireComponent(typeof(CleanerBot))]
    public class CleanerBotPlaceholderVisual : MonoBehaviour
    {
        public bool buildPlaceholder = true;
        public bool showStateLabel = true;
        public bool playBeeps = true;

        public Renderer statusLight;
        public Transform brush;
        public TextMesh stateLabel;

        CleanerBot bot;
        CleanerBotMotor motor;
        Material lightMat;
        AudioSource audioSource;
        AudioClip beepClip, catchClip;
        float brushAngle;

        static readonly Color Aqua = new Color(0.62f, 0.91f, 0.85f);
        static readonly Color Coffee = new Color(0.62f, 0.40f, 0.20f);
        static readonly Color Signal = new Color(0.85f, 0.28f, 0.09f);
        static readonly Color Ivory = new Color(0.87f, 0.84f, 0.77f);
        static readonly Color Off = new Color(0.12f, 0.12f, 0.12f);

        void Awake()
        {
            bot = GetComponent<CleanerBot>();
            motor = GetComponent<CleanerBotMotor>();
            if (buildPlaceholder && transform.Find("Placeholder") == null) Build();
            bot.Beep += OnBeep;
            bot.GlueCaught += OnCaught;
            if (playBeeps)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.spatialBlend = 1f;
                audioSource.playOnAwake = false;
                audioSource.volume = 0.35f;
                beepClip = Tone("CleanerBot_Bip", 1320f, 0.09f);
                catchClip = Tone("CleanerBot_Gloup", 420f, 0.22f);
            }
        }

        void OnDestroy()
        {
            if (bot != null)
            {
                bot.Beep -= OnBeep;
                bot.GlueCaught -= OnCaught;
            }
        }

        static AudioClip Tone(string name, float freq, float seconds)
        {
            int rate = 22050;
            int n = Mathf.CeilToInt(rate * seconds);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / rate;
                float env = Mathf.Sin(Mathf.PI * i / n);
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.6f;
            }
            var clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        void OnBeep() { if (audioSource != null && beepClip != null) audioSource.PlayOneShot(beepClip); }
        void OnCaught(CleanerBotGlueTarget g) { if (audioSource != null && catchClip != null) audioSource.PlayOneShot(catchClip); }

        static Material MakeMat(Color c, bool emissive)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.color = c;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (emissive && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * 1.5f);
            }
            return m;
        }

        static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        void Build()
        {
            var root = new GameObject("Placeholder");
            root.transform.SetParent(transform, false);
            var body = MakeMat(new Color(0.20f, 0.19f, 0.18f), false);
            var steel = MakeMat(new Color(0.78f, 0.77f, 0.74f), false);
            var rubber = MakeMat(new Color(0.15f, 0.15f, 0.14f), false);

            // Disc: cylinder primitive is 2 units high, so 0.075 gives 0.15 m; 0.45 m across.
            Part(PrimitiveType.Cylinder, "Body", root.transform, new Vector3(0f, 0.075f, 0f), new Vector3(0.45f, 0.075f, 0.45f), body);
            Part(PrimitiveType.Cylinder, "TopRing", root.transform, new Vector3(0f, 0.151f, 0f), new Vector3(0.30f, 0.003f, 0.30f), steel);
            var led = Part(PrimitiveType.Sphere, "StatusLight", root.transform, new Vector3(0f, 0.158f, 0.06f), Vector3.one * 0.035f, MakeMat(Aqua, true));
            statusLight = led.GetComponent<Renderer>();
            lightMat = statusLight.material;

            var brushGo = new GameObject("Brush");
            brushGo.transform.SetParent(root.transform, false);
            brushGo.transform.localPosition = new Vector3(0f, 0.012f, 0.17f);
            Part(PrimitiveType.Cylinder, "BrushCore", brushGo.transform, Vector3.zero, new Vector3(0.03f, 0.06f, 0.03f), rubber).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            for (int i = 0; i < 3; i++)
            {
                var blade = Part(PrimitiveType.Cube, "Bristle_" + i, brushGo.transform, Vector3.zero, new Vector3(0.12f, 0.004f, 0.012f), rubber);
                blade.transform.localRotation = Quaternion.Euler(0f, i * 60f, 0f);
            }
            brush = brushGo.transform;

            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                Part(PrimitiveType.Cylinder, "Magnet_" + i, root.transform, new Vector3(Mathf.Cos(a) * 0.15f, 0.004f, Mathf.Sin(a) * 0.15f), new Vector3(0.05f, 0.004f, 0.05f), steel);
            }

            if (showStateLabel)
            {
                var labelGo = new GameObject("StateLabel");
                labelGo.transform.SetParent(root.transform, false);
                labelGo.transform.localPosition = new Vector3(0f, 0.28f, 0f);
                stateLabel = labelGo.AddComponent<TextMesh>();
                stateLabel.characterSize = 0.02f;
                stateLabel.fontSize = 64;
                stateLabel.anchor = TextAnchor.LowerCenter;
                stateLabel.alignment = TextAlignment.Center;
                stateLabel.color = new Color(0.15f, 0.12f, 0.10f);
            }
        }

        void LateUpdate()
        {
            if (bot == null) return;
            Color c;
            switch (bot.State)
            {
                case CleanerBotState.Patrouille: c = Aqua; break;
                case CleanerBotState.VersFlaque: c = Coffee; break;
                case CleanerBotState.AspireFlaque: c = Coffee * (Mathf.Sin(Time.time * 10f) > 0f ? 1f : 0.5f); break;
                case CleanerBotState.VersGlue: c = Signal * 0.7f; break;
                case CleanerBotState.PrepareAspiration: c = Signal * bot.Telegraph01 + Ivory * (1f - bot.Telegraph01); break;
                case CleanerBotState.AspireGlue: c = Signal; break;
                case CleanerBotState.GlueRecrachee: c = Ivory; break;
                case CleanerBotState.RepriseRonde: c = Aqua * 0.6f; break;
                case CleanerBotState.CourtCircuite: c = Mathf.Sin(Time.time * 30f) > 0f ? Ivory : Off; break;
                default: c = Aqua; break;
            }
            if (statusLight != null)
            {
                if (lightMat == null) lightMat = statusLight.material;
                lightMat.color = c;
                if (lightMat.HasProperty("_BaseColor")) lightMat.SetColor("_BaseColor", c);
                if (lightMat.HasProperty("_EmissionColor")) lightMat.SetColor("_EmissionColor", c * 1.6f);
            }
            if (brush != null)
            {
                float spin = bot.State == CleanerBotState.CourtCircuite ? 0f : 120f + bot.Suction01 * 900f;
                brushAngle += spin * Time.deltaTime;
                brush.localRotation = Quaternion.Euler(0f, brushAngle, 0f);
            }
            if (stateLabel != null)
            {
                stateLabel.text = Label(bot.State);
                if (Camera.main != null)
                    stateLabel.transform.rotation = Quaternion.LookRotation(stateLabel.transform.position - Camera.main.transform.position, Vector3.up);
            }
        }

        public static string Label(CleanerBotState s)
        {
            switch (s)
            {
                case CleanerBotState.Patrouille: return "Patrouille";
                case CleanerBotState.VersFlaque: return "Vers la flaque";
                case CleanerBotState.AspireFlaque: return "Aspire la flaque";
                case CleanerBotState.VersGlue: return "Vers la glue";
                case CleanerBotState.PrepareAspiration: return "Prepare l'aspiration";
                case CleanerBotState.AspireGlue: return "Aspire la glue";
                case CleanerBotState.GlueRecrachee: return "Glue recrachee";
                case CleanerBotState.RepriseRonde: return "Reprise de la ronde";
                case CleanerBotState.CourtCircuite: return "Court-circuite";
            }
            return s.ToString();
        }

        void OnDrawGizmos()
        {
            if (bot == null) bot = GetComponent<CleanerBot>();
            if (motor == null) motor = GetComponent<CleanerBotMotor>();
            if (bot == null || motor == null) return;
            Gizmos.color = new Color(1f, 0.4f, 0.1f, 0.8f);
            Vector3 o = transform.position + motor.SurfaceNormal * 0.02f;
            Vector3 l = Quaternion.AngleAxis(-bot.suctionConeHalfAngle, motor.SurfaceNormal) * motor.Heading;
            Vector3 r = Quaternion.AngleAxis(bot.suctionConeHalfAngle, motor.SurfaceNormal) * motor.Heading;
            Gizmos.DrawLine(o, o + l * bot.suctionReach);
            Gizmos.DrawLine(o, o + r * bot.suctionReach);
        }
    }
}
