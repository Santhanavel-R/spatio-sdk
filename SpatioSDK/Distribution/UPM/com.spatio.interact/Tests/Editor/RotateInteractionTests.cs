using NUnit.Framework;
using Oculus.Interaction;
using UnityEngine;

namespace Spatio.Interact.Tests
{
    public class RotateInteractionTests
    {
        private GameObject rootGo;
        private RotateInteractionDriver driver;

        [SetUp]
        public void SetUp()
        {
            rootGo = new GameObject("TestRotateObject");
            rootGo.AddComponent<Grabbable>();
            rootGo.AddComponent<OneGrabRotateTransformer>();
            driver = rootGo.AddComponent<RotateInteractionDriver>();
            driver.ConfigureContinuousConstraints(RotateInteractionDriver.RotationDirection.Clockwise, 1800f);
            driver.InitializeAngleTracking();
        }

        [TearDown]
        public void TearDown()
        {
            if (rootGo != null)
            {
                Object.DestroyImmediate(rootGo);
            }
        }

        [Test]
        public void Driver_CumulativeAngle_TracksMultiTurnPast360()
        {
            // Rotate in 90-degree increments up to 1080° (3 turns)
            for (int step = 1; step <= 12; step++)
            {
                rootGo.transform.localEulerAngles = new Vector3(0f, 0f, (step * 90f) % 360f);
                driver.Refresh();
            }

            Assert.AreEqual(1080f, driver.CumulativeAngle, 0.5f);
        }

        [Test]
        public void Driver_CumulativeAngle_TracksFiveTurns1800()
        {
            for (int step = 1; step <= 20; step++)
            {
                rootGo.transform.localEulerAngles = new Vector3(0f, 0f, (step * 90f) % 360f);
                driver.Refresh();
            }

            Assert.AreEqual(1800f, driver.CumulativeAngle, 0.5f);
        }

        [Test]
        public void Driver_CumulativeAngle_ReducesOnReverseMovement()
        {
            // +180°
            rootGo.transform.localEulerAngles = new Vector3(0f, 0f, 90f);
            driver.Refresh();
            rootGo.transform.localEulerAngles = new Vector3(0f, 0f, 180f);
            driver.Refresh();

            // -90° back
            rootGo.transform.localEulerAngles = new Vector3(0f, 0f, 90f);
            driver.Refresh();

            Assert.AreEqual(90f, driver.CumulativeAngle, 0.5f);
        }
    }
}
