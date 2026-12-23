using System;
using System.Collections.Generic;
using UnityEngine;

namespace StationInvaders.Morphing
{
    /// <summary>
    /// Pilote les shape keys standard de la glue : « gonfle » (vessie de flottaison) et « ecrase »
    /// (passage en fissure). Les noms sont ceux des candidats A, B et C ; « repos » est la forme de base.
    /// Fonctionne avec n'importe quel candidat : tous les SkinnedMeshRenderer enfants qui portent ces
    /// clés sont pilotés ensemble (corps, yeux, bouche, noyau).
    /// </summary>
    [DisallowMultipleComponent]
    public class GlueShapeKeys : MonoBehaviour
    {
        [Tooltip("Nom de la shape key de gonflement.")]
        public string inflateKey = "gonfle";
        [Tooltip("Nom de la shape key d'écrasement.")]
        public string squashKey = "ecrase";
        [Tooltip("Cherche aussi les renderers des enfants inactifs.")]
        public bool includeInactive = true;

        struct Binding
        {
            public SkinnedMeshRenderer renderer;
            public int inflate;
            public int squash;
        }

        readonly List<Binding> bindings = new List<Binding>();
        bool bound;

        /// <summary>Nombre de renderers liés qui portent au moins une des deux clés.</summary>
        public int BoundRendererCount { get { EnsureBound(); return bindings.Count; } }
        public bool HasShapeKeys { get { return BoundRendererCount > 0; } }
        public float InflateWeight { get; private set; }
        public float SquashWeight { get; private set; }

        void Awake() { EnsureBound(); }

        /// <summary>Relit la hiérarchie (à appeler si le modèle de glue est remplacé à l'exécution).</summary>
        public void Rebind()
        {
            bound = false;
            EnsureBound();
        }

        void EnsureBound()
        {
            if (bound) return;
            bound = true;
            bindings.Clear();
            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive))
            {
                var mesh = smr.sharedMesh;
                if (mesh == null || mesh.blendShapeCount == 0) continue;
                int gi = FindKey(mesh, inflateKey);
                int si = FindKey(mesh, squashKey);
                if (gi < 0 && si < 0) continue;
                bindings.Add(new Binding { renderer = smr, inflate = gi, squash = si });
            }
        }

        static int FindKey(Mesh mesh, string wanted)
        {
            if (string.IsNullOrEmpty(wanted)) return -1;
            for (int i = 0; i < mesh.blendShapeCount; i++)
            {
                string n = mesh.GetBlendShapeName(i);
                if (string.Equals(n, wanted, StringComparison.OrdinalIgnoreCase)) return i;
                // Certains exports préfixent la clé (« Char_Glue.gonfle », « Key.gonfle »).
                int dot = n.LastIndexOf('.');
                if (dot >= 0 && string.Equals(n.Substring(dot + 1), wanted, StringComparison.OrdinalIgnoreCase)) return i;
            }
            return -1;
        }

        /// <summary>Applique les poids (0–1). Les deux formes ne se cumulent pas : la plus forte domine.</summary>
        public void Apply(float inflate01, float squash01)
        {
            EnsureBound();
            inflate01 = Mathf.Clamp01(inflate01);
            squash01 = Mathf.Clamp01(squash01);
            if (inflate01 > 0f && squash01 > 0f)
            {
                if (inflate01 >= squash01) squash01 = 0f; else inflate01 = 0f;
            }
            InflateWeight = inflate01;
            SquashWeight = squash01;
            for (int i = 0; i < bindings.Count; i++)
            {
                var b = bindings[i];
                if (b.renderer == null) continue;
                if (b.inflate >= 0) b.renderer.SetBlendShapeWeight(b.inflate, inflate01 * 100f);
                if (b.squash >= 0) b.renderer.SetBlendShapeWeight(b.squash, squash01 * 100f);
            }
        }

        /// <summary>Liste lisible des clés trouvées, pour la vérification.</summary>
        public string Describe()
        {
            EnsureBound();
            var parts = new List<string>();
            foreach (var b in bindings)
            {
                if (b.renderer == null) continue;
                var m = b.renderer.sharedMesh;
                parts.Add(b.renderer.name + "[" + (b.inflate >= 0 ? m.GetBlendShapeName(b.inflate) : "-") + "," + (b.squash >= 0 ? m.GetBlendShapeName(b.squash) : "-") + "]");
            }
            return string.Join(" ", parts);
        }
    }
}
