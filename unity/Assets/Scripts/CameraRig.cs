using UnityEngine;

namespace Suret.Game
{
    /// <summary>Shows the whole arena on any screen shape, and shakes when something heavy happens.</summary>
    public sealed class CameraRig
    {
        private readonly Camera _camera;

        public CameraRig(Camera camera)
        {
            _camera = camera;
            _camera.orthographic = true;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color32(16, 11, 13, 255);
        }

        public void Update(float shake)
        {
            _camera.orthographicSize = Mathf.Max(Stage.Height / 2, Stage.Width / 2 / _camera.aspect);
            var move = shake > 0 ? Random.insideUnitCircle * 2 : Vector2.zero;   // only the picture is random, the rules never see this
            _camera.transform.position = new Vector3(move.x, move.y, -10);
        }

        public Vector3 WorldUnder(Vector2 screenPoint) => _camera.ScreenToWorldPoint(new Vector3(screenPoint.x, screenPoint.y, 10));
    }
}
