using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace VC5PvE.SharedAP.Tests
{
    public sealed class SharedBoardOrbitTests
    {
        static readonly MethodInfo Pointer = typeof(SharedBattleController)
            .GetMethod("ProcessBoardPointer", BindingFlags.Instance | BindingFlags.NonPublic);
        GameObject host;
        SharedBattleController flow;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return SharedLegacyInteractionTests.EmptyScene();
            host = new GameObject("Shared board orbit fixture");
            flow = host.AddComponent<SharedBattleController>();
            flow.InitializeForTests(17);
            flow.BuildPresentation();
            flow.Restart(false);
            yield return null;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(host);

        [UnityTest]
        public IEnumerator BlankDragChangesViewWithoutSpendingAndGridAndClickFollowIt()
        {
            var camera = flow.ViewCamera;
            var initial = camera.transform.rotation;
            var initialPosition = camera.transform.position;
            var selected = flow.SelectedId;
            int ap = flow.State.Ap, hand = flow.State.Hand.Count;
            var blank = BlankPoint(camera);
            SendPointer(blank, true, true, false);
            SendPointer(blank + Vector2.right * 2, false, false, true);
            Assert.That(Quaternion.Angle(initial, camera.transform.rotation), Is.LessThan(.01f));

            var end = blank + Vector2.right * camera.pixelHeight * .4f;
            SendPointer(blank, true, true, false);
            SendPointer(end, false, true, false);
            SendPointer(end, false, false, true);
            Assert.That(Quaternion.Angle(initial, camera.transform.rotation), Is.GreaterThan(20));
            Assert.That(camera.transform.position.magnitude, Is.EqualTo(initialPosition.magnitude).Within(.001f));
            Assert.That(camera.transform.position.y, Is.EqualTo(initialPosition.y).Within(.001f));
            Assert.AreEqual(selected, flow.SelectedId);
            Assert.AreEqual(ap, flow.State.Ap);
            Assert.AreEqual(hand, flow.State.Hand.Count);

            yield return null; // Unit billboards and their hit geometry face the camera in LateUpdate.
            var mage = flow.State.Find("mage").Position;
            var cell = new GridPos(mage.X, mage.Y);
            var screen = camera.WorldToScreenPoint(flow.Board.World(cell));
            Assert.IsTrue(flow.Board.ScreenToGrid(screen, out var resolved));
            Assert.AreEqual(cell, resolved);
            SendPointer(screen, true, true, false);
            Assert.AreEqual("mage", flow.SelectedId);
            SendPointer(end, false, true, false);
            SendPointer(end, false, false, true);
            Assert.AreEqual("mage", flow.SelectedId);
            Assert.AreEqual(ap, flow.State.Ap);

            flow.Restart(false);
            Assert.That(Quaternion.Angle(initial, camera.transform.rotation), Is.LessThan(.01f));
            Assert.That(Vector3.Distance(initialPosition, camera.transform.position), Is.LessThan(.001f));
        }

        [Test]
        public void NearBoardEdgeFollowsHorizontalDragAndReversal()
        {
            var camera = flow.ViewCamera;
            var nearEdge = Vector3.ProjectOnPlane(camera.transform.position, Vector3.up).normalized * 2f;
            float initialX = camera.WorldToScreenPoint(nearEdge).x;
            var start = BlankPoint(camera);
            float distance = Mathf.Min(camera.pixelWidth, camera.pixelHeight) * .2f;
            SendPointer(start, true, true, false);
            SendPointer(start + Vector2.left * distance, false, true, false);
            float leftX = camera.WorldToScreenPoint(nearEdge).x;
            Assert.That(leftX, Is.LessThan(initialX - 1f), "The near board edge should follow a left drag.");
            SendPointer(start, false, false, true);
            Assert.That(camera.WorldToScreenPoint(nearEdge).x, Is.EqualTo(initialX).Within(.1f),
                "Dragging right to the starting point should bring the board back.");
        }

        [Test]
        public void BoardDragDoesNotRotateDuringCardTargetingOrFocusTutorial()
        {
            var camera = flow.ViewCamera;
            var initial = camera.transform.rotation;
            var card = flow.State.Hand.Find(item => item.Kind == SCard.Move);
            flow.BeginCardDrag(card.Id);
            Assert.IsTrue(flow.DropCardOn("mage"));
            Assert.AreEqual(SharedInputStage.Landing, flow.Stage);
            DragFromBlank(camera);
            Assert.That(Quaternion.Angle(initial, camera.transform.rotation), Is.LessThan(.01f));
            Assert.AreEqual(SharedInputStage.Landing, flow.Stage);
            Assert.AreEqual(6, flow.State.Ap);

            flow.Restart(true);
            Assert.IsTrue(flow.FocusTutorialActive);
            DragFromBlank(camera);
            Assert.That(Quaternion.Angle(initial, camera.transform.rotation), Is.LessThan(.01f));
        }

        static Vector2 BlankPoint(Camera camera) =>
            new Vector2(camera.pixelRect.xMax - 8, camera.pixelRect.center.y + camera.pixelHeight * .24f);

        void DragFromBlank(Camera camera)
        {
            var blank = BlankPoint(camera);
            var end = blank - Vector2.right * camera.pixelHeight * .25f;
            SendPointer(blank, true, true, false);
            SendPointer(end, false, true, false);
            SendPointer(end, false, false, true);
        }

        void SendPointer(Vector2 point, bool pressed, bool held, bool released) =>
            Pointer.Invoke(flow, new object[] {point, pressed, held, released});
    }
}
