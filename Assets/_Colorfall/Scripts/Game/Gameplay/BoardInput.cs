using System;
using System.Collections.Generic;
using Colorfall.Core;
using Colorfall.Shell;
using Colorfall.Visual;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Colorfall.Gameplay
{
    /// <summary>
    /// Touch/mouse construction controls (GDD 7.4):
    ///  drag from inventory → place · tap → select · tap selected → rotate ·
    ///  long-press or drag a placed pipe → reposition · drag off the board → return to inventory.
    /// </summary>
    public sealed class BoardInput : MonoBehaviour
    {
        public Board Board;
        public BoardView View;
        public CameraRig Rig;
        public bool Enabled = true;
        public Func<Vector2, bool> IsOverInventory; // screen point over the inventory bar?

        public Cell? Selected { get; private set; }
        public event Action<Cell> Placed;
        public event Action<Cell> Rotated;
        public event Action<Cell> Moved;
        public event Action Removed;
        public event Action<Cell> TappedLocked;

        const float LongPress = 0.32f;
        float SlopPx => Mathf.Max(14f, Screen.dpi > 0 ? Screen.dpi * 0.09f : 18f);

        enum Mode { Idle, Pressing, DragPiece, DragNew }
        Mode mode;
        Vector2 pressPos;
        float pressTime;
        Cell pressCell;
        bool pressOnPiece;
        PieceType newType;
        PieceView dragView;
        Cell? dropCell;
        bool dropValid;

        Vector2 PointerPos => Pointer.current != null ? Pointer.current.position.ReadValue() : Vector2.zero;
        bool PointerDown => Pointer.current != null && Pointer.current.press.isPressed;

        static readonly List<RaycastResult> uiHits = new List<RaycastResult>();

        static bool OverUI(Vector2 pos)
        {
            if (EventSystem.current == null) return false;
            var data = new PointerEventData(EventSystem.current) { position = pos };
            uiHits.Clear();
            EventSystem.current.RaycastAll(data, uiHits);
            return uiHits.Count > 0;
        }

        bool PickCell(Vector2 screen, out Cell cell)
        {
            cell = default;
            // Prefer the pipe plane (pieces stand on tiles), fall back to the tile plane.
            if (Rig.PlanePoint(screen, PieceBuilder.PipeY * 0.5f, out var p) && View.TryCellAt(p, out cell)) return true;
            return false;
        }

        // ---------------------------------------------------------------- inventory entry point

        /// <summary>Called by an inventory slot when the player starts dragging a new piece out of it.</summary>
        public void BeginNewPiece(PieceType type)
        {
            if (!Enabled || Board.Remaining(type) == 0) return;
            CancelDrag();
            mode = Mode.DragNew;
            newType = type;
            var inst = new PieceInstance { Type = type, Rotation = 0, PlayerPlaced = true, Capacity = Board.Level.ReservoirCapacity };
            dragView = PieceBuilder.Build(inst, View.Theme, View.transform);
            dragView.transform.localScale = Vector3.one * 0.5f;
            Tween.Scale(dragView.transform, Vector3.one * 1.08f, 0.2f, Ease.OutBack);
            App.I?.Audio.Play("pickup", 0.7f);
            App.I?.Haptics.Light();
            UpdateDrag();
        }

        void Update()
        {
            if (!Enabled)
            {
                if (mode != Mode.Idle) CancelDrag();
                return;
            }
            bool down = PointerDown;
            switch (mode)
            {
                case Mode.Idle:
                    if (down && Pointer.current.press.wasPressedThisFrame)
                    {
                        var pos = PointerPos;
                        if (OverUI(pos)) break;
                        if (!PickCell(pos, out var c)) { Select(null); break; }
                        pressPos = pos;
                        pressTime = Time.unscaledTime;
                        pressCell = c;
                        var p = Board.At(c);
                        pressOnPiece = p != null && p.PlayerPlaced;
                        mode = Mode.Pressing;
                    }
                    break;

                case Mode.Pressing:
                    if (!down)
                    {
                        mode = Mode.Idle;
                        Tap(pressCell);
                        break;
                    }
                    if (pressOnPiece && ((PointerPos - pressPos).magnitude > SlopPx || Time.unscaledTime - pressTime > LongPress))
                        BeginDragPiece();
                    else if (!pressOnPiece && (PointerPos - pressPos).magnitude > SlopPx)
                        mode = Mode.Idle; // a swipe on empty space does nothing
                    break;

                case Mode.DragPiece:
                case Mode.DragNew:
                    if (down) UpdateDrag();
                    else Drop();
                    break;
            }
        }

        void Tap(Cell c)
        {
            var p = Board.At(c);
            if (p == null) { Select(null); return; }
            if (!p.PlayerPlaced)
            {
                Select(null);
                if (p.Type != PieceType.Source && p.Type != PieceType.Destination) TappedLocked?.Invoke(c);
                var v = View.ViewAt(c);
                if (v != null) Tween.Punch(v.transform, 0.05f, 0.25f);
                return;
            }
            if (Selected.HasValue && Selected.Value == c)
            {
                if (Board.Rotate(c) == BoardOpResult.Ok)
                {
                    App.I?.Audio.Play("rotate", 0.75f);
                    App.I?.Haptics.Light();
                    Rotated?.Invoke(c);
                }
            }
            else
            {
                Select(c);
                App.I?.Audio.Play("select", 0.6f);
            }
        }

        public void Select(Cell? c)
        {
            Selected = c;
            View.Select(c);
        }

        void BeginDragPiece()
        {
            dragView = View.ViewAt(pressCell);
            if (dragView == null) { mode = Mode.Idle; return; }
            mode = Mode.DragPiece;
            Select(null);
            Tween.KillOwner(dragView.transform);
            Tween.Scale(dragView.transform, Vector3.one * 1.08f, 0.15f, Ease.OutBack);
            App.I?.Audio.Play("pickup", 0.7f);
            App.I?.Haptics.Light();
            UpdateDrag();
        }

        void UpdateDrag()
        {
            if (dragView == null) return;
            var screen = PointerPos;
            bool overInv = IsOverInventory != null && IsOverInventory(screen);
            dropCell = null;
            dropValid = false;
            if (!overInv && PickCell(screen, out var c))
            {
                dropCell = c;
                if (mode == Mode.DragNew) dropValid = Board.CanPlace(newType, c) == BoardOpResult.Ok;
                else dropValid = c == pressCell || (Board.Level.KindAt(c) == CellKind.Empty && Board.At(c) == null);
            }
            View.Hover(dropCell, dropValid);
            // Follow the finger, lifted above the board and nudged up so the finger doesn't hide it.
            if (Rig.PlanePoint(screen, 0.5f, out var p))
            {
                var target = dropValid && dropCell.HasValue ? View.CellPos(dropCell.Value) + Vector3.up * 0.35f : p + Vector3.forward * 0.35f;
                var cur = dragView.transform.position;
                // Frame-rate independent smoothing (same feel at 30 and 60 fps).
                float rate = dropValid ? 36f : 55f;
                dragView.transform.position = Vector3.Lerp(cur, target, 1f - Mathf.Exp(-rate * Time.unscaledDeltaTime));
            }
        }

        void Drop()
        {
            View.Hover(null, false);
            var screen = PointerPos;
            bool overInv = IsOverInventory != null && IsOverInventory(screen);
            if (mode == Mode.DragNew)
            {
                var v = dragView;
                dragView = null;
                mode = Mode.Idle;
                if (v != null) Destroy(v.gameObject);
                if (dropValid && dropCell.HasValue && Board.Place(newType, dropCell.Value) == BoardOpResult.Ok)
                {
                    App.I?.Audio.Play("place", 0.85f);
                    App.I?.Haptics.Medium();
                    Select(dropCell.Value);
                    Placed?.Invoke(dropCell.Value);
                }
                else App.I?.Audio.Play("cancel", 0.5f);
                return;
            }

            // Repositioning an existing piece
            var view = dragView;
            dragView = null;
            mode = Mode.Idle;
            if (view != null) Tween.Scale(view.transform, Vector3.one, 0.2f, Ease.OutBack);
            if (overInv || (!dropCell.HasValue && !OverUI(screen) && !PickCell(screen, out _)) || (overInv))
            {
                if (Board.Remove(pressCell) == BoardOpResult.Ok)
                {
                    App.I?.Audio.Play("remove", 0.7f);
                    Removed?.Invoke();
                    return;
                }
            }
            if (dropValid && dropCell.HasValue && dropCell.Value != pressCell)
            {
                if (Board.Move(pressCell, dropCell.Value) == BoardOpResult.Ok)
                {
                    App.I?.Audio.Play("place", 0.8f);
                    App.I?.Haptics.Light();
                    Select(dropCell.Value);
                    Moved?.Invoke(dropCell.Value);
                    return;
                }
            }
            // Snap back
            if (view != null) Tween.Move(view.transform, View.transform.InverseTransformPoint(View.CellPos(pressCell)), 0.2f);
        }

        public void CancelDrag()
        {
            View.Hover(null, false);
            if (mode == Mode.DragNew && dragView != null) Destroy(dragView.gameObject);
            else if (mode == Mode.DragPiece && dragView != null)
            {
                Tween.Scale(dragView.transform, Vector3.one, 0.15f);
                Tween.Move(dragView.transform, View.transform.InverseTransformPoint(View.CellPos(pressCell)), 0.2f);
            }
            dragView = null;
            mode = Mode.Idle;
        }

        public bool IsDragging => mode == Mode.DragNew || mode == Mode.DragPiece;
    }
}
