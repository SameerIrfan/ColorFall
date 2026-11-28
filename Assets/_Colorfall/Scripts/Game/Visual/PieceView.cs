using Colorfall.Core;
using UnityEngine;

namespace Colorfall.Visual
{
    public enum PortMarkerState { Hidden, Open, Connected, Bad }

    /// <summary>Visual of one piece on the board. Knows nothing about rules; it only shows what it's told.</summary>
    public sealed class PieceView : MonoBehaviour
    {
        public PieceInstance Piece { get; private set; }
        public Transform Rot { get; private set; }
        public Transform Badge;
        public Transform Crown;

        readonly LiquidSurface[] arms = new LiquidSurface[4];   // by LOCAL direction
        readonly MeshRenderer[] markers = new MeshRenderer[4];  // by LOCAL direction
        readonly PortMarkerState[] markerState = new PortMarkerState[4];
        LiquidSurface hub;
        int rotation;
        bool bloomed;

        public void Init(PieceInstance p, Transform rot) { Piece = p; Rot = rot; }
        public void SetArm(Dir local, LiquidSurface s) => arms[(int)local] = s;
        public void SetHub(LiquidSurface s) => hub = s;
        public void SetPortMarker(Dir local, MeshRenderer r) { markers[(int)local] = r; r.enabled = false; }

        public LiquidSurface Hub => hub;

        Dir ToLocal(Dir world) => world.Rotate(-rotation);

        public LiquidSurface ArmWorld(Dir world) => arms[(int)ToLocal(world)];

        public void SetRotation(int r, bool animate)
        {
            rotation = ((r % 4) + 4) % 4;
            var target = Quaternion.Euler(0, rotation * 90f, 0);
            Tween.KillOwner(Rot);
            if (animate)
            {
                Tween.Rotate(Rot, target, 0.28f, Ease.OutBack);
                Tween.Punch(transform, 0.06f, 0.25f);
            }
            else Rot.localRotation = target;
        }

        public void ResetLiquid()
        {
            foreach (var a in arms) a?.Set(Palette.Cyan, 0f, true);
            if (hub != null)
            {
                if (Piece.Type == PieceType.Source) hub.Set(Palette.Liquid(Piece.Color), 0.82f, true, 0.004f);
                else hub.Set(Palette.Cyan, 0f, true);
            }
            if (bloomed) SetBloom(false, Piece.Color, false);
        }

        public void SetPortMarkerWorld(Dir world, PortMarkerState s)
        {
            var m = markers[(int)ToLocal(world)];
            if (m == null) return;
            var local = (int)ToLocal(world);
            if (markerState[local] == s && m.enabled == (s != PortMarkerState.Hidden && s != PortMarkerState.Connected)) return;
            markerState[local] = s;
            switch (s)
            {
                case PortMarkerState.Open:
                    m.enabled = true;
                    m.sharedMaterial = Mats.Unlit(new Color(1f, 0.9f, 0.62f, 0.55f), true, 0.55f);
                    break;
                case PortMarkerState.Bad:
                    m.enabled = true;
                    m.sharedMaterial = Mats.Unlit(new Color(1f, 0.35f, 0.3f, 1f), true, 0.3f);
                    break;
                default:
                    m.enabled = false;
                    break;
            }
        }

        public void HideAllMarkers()
        {
            for (int i = 0; i < 4; i++) if (markers[i] != null) { markers[i].enabled = false; markerState[i] = PortMarkerState.Hidden; }
        }

        /// <summary>Open (or close) the destination's flower / light its lamp.</summary>
        public void SetBloom(bool on, LiquidColor color, bool animate = true)
        {
            bloomed = on;
            if (Crown == null) return;
            var head = Crown.Find("head");
            if (head == null) return;
            var c = Palette.Liquid(color);
            // Closed buds carry a soft hint of the colour they need; open blooms glow.
            var bud = Color.Lerp(Palette.Porcelain, c, 0.45f);
            var mat = Mats.Ceramic(on ? c : bud, 70f, 0.6f, false, 0.35f, on ? 0.35f : 0f);
            foreach (Transform pivot in head)
            {
                var petal = pivot.Find("p");
                if (petal != null)
                {
                    petal.GetComponent<MeshRenderer>().sharedMaterial = mat;
                    var target = Quaternion.Euler(on ? -78f : -12f, 0, 0);
                    if (animate) Tween.Rotate(petal, target, 0.9f, Ease.OutElastic, Random.Range(0f, 0.15f));
                    else petal.localRotation = target;
                }
            }
            // World 3 crystals: the closed cluster fans open and lights up
            foreach (Transform pivot in head)
            {
                var shard = pivot.Find("c");
                if (shard == null) continue;
                shard.GetComponent<MeshRenderer>().sharedMaterial = Mats.Ceramic(on ? c : Color.Lerp(Color.white, c, 0.25f), 90f, 0.8f, false, 0.45f, on ? 1.2f : 0f);
                var target = Quaternion.Euler(on ? -30f : -6f, 0, 0);
                if (animate) Tween.Rotate(shard, target, 0.8f, Ease.OutBack, Random.Range(0f, 0.12f));
                else shard.localRotation = target;
            }
            var bulb = head.Find("bulb");
            if (bulb != null) bulb.GetComponent<MeshRenderer>().sharedMaterial = Mats.Ceramic(on ? c : Color.white, 90f, 0.8f, false, 0.6f, on ? 1.6f : 0f);
            if (animate && on) Tween.Punch(Crown, 0.25f, 0.5f);
        }
    }
}
