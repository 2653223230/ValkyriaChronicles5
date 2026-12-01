using UnityEngine;

namespace VC5PvE.SharedAP
{
    public sealed partial class SharedBattleController
    {
        Camera orbitCamera;
        Vector3 initialCameraPosition;
        Quaternion initialCameraRotation;
        Vector2 orbitStart;
        float orbitStartAngle, orbitAngle;
        bool orbitCaptured, orbitMoved;

        bool CanOrbit => !FocusTutorialActive && Stage == SharedInputStage.Idle &&
            PendingCardId == null && !IsDragging && ViewCamera != null;

        void UpdateBoardPointer()
        {
            if (Input.touchCount > 1)
            {
                CancelBoardOrbitGesture();
                return;
            }

            if (Input.touchCount == 1)
            {
                var touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Canceled)
                {
                    CancelBoardOrbitGesture();
                    return;
                }
                ProcessBoardPointer(touch.position, touch.phase == TouchPhase.Began,
                    touch.phase != TouchPhase.Ended, touch.phase == TouchPhase.Ended);
                return;
            }

            ProcessBoardPointer(Input.mousePosition, Input.GetMouseButtonDown(0),
                Input.GetMouseButton(0), Input.GetMouseButtonUp(0));
        }

        void ProcessBoardPointer(Vector2 point, bool pressed, bool held, bool released)
        {
            if (orbitCaptured)
            {
                if (CanOrbit && (held || released)) DragBoardOrbit(point);
                if (!CanOrbit || released || !held) CancelBoardOrbitGesture();
                return;
            }

            if (pressed && Time.frameCount != ignoreClickFrame && CanOrbit && IsBlankBoardPointer(point))
            {
                orbitCaptured = true;
                orbitStart = point;
                orbitStartAngle = orbitAngle;
                return;
            }

            InspectBoardPointer(point, pressed);
        }

        bool IsBlankBoardPointer(Vector2 point)
        {
            if (!ViewCamera.pixelRect.Contains(point)) return false;
            DropRecipient(point, out bool blocked);
            if (blocked || PickUnit(point) != null) return false;
            if (!Board.ScreenToGrid(point, out var grid)) return true;

            var cell = new SPos(grid.X, grid.Y);
            return State.UnitAt(cell) == null && !State.Obstacles.Contains(cell) &&
                !idleMoveCells.Contains(cell) && !idleAttackCells.Contains(cell);
        }

        void DragBoardOrbit(Vector2 point)
        {
            float viewportSize = Mathf.Max(1f, Mathf.Min(ViewCamera.pixelWidth, ViewCamera.pixelHeight));
            float delta = point.x - orbitStart.x;
            if (!orbitMoved && Mathf.Abs(delta) < Mathf.Max(6f, viewportSize * .012f)) return;
            orbitMoved = true;

            if (orbitCamera != ViewCamera)
            {
                orbitCamera = ViewCamera;
                initialCameraPosition = ViewCamera.transform.position;
                initialCameraRotation = ViewCamera.transform.rotation;
                orbitStartAngle = 0;
            }

            orbitAngle = Mathf.Repeat(orbitStartAngle - delta * 180f / viewportSize, 360f);
            var turn = Quaternion.AngleAxis(orbitAngle, Vector3.up);
            // BoardView.World centers the battlefield at the world origin.
            ViewCamera.transform.SetPositionAndRotation(turn * initialCameraPosition, turn * initialCameraRotation);
            Board.FaceSceneryToCamera();
        }

        void CancelBoardOrbitGesture()
        {
            orbitCaptured = false;
            orbitMoved = false;
        }

        void ResetBoardOrbit()
        {
            CancelBoardOrbitGesture();
            orbitAngle = 0;
            if (orbitCamera == null || orbitCamera != ViewCamera) return;
            orbitCamera.transform.SetPositionAndRotation(initialCameraPosition, initialCameraRotation);
            if (Board != null) Board.FaceSceneryToCamera();
        }
    }
}
