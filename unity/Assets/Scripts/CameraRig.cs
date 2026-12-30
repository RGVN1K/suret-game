using UnityEngine;

namespace Suret.Game
{
    /// <summary>
    /// Shows the arena in the middle of the page, with room above and below for the hud, on any screen shape.
    /// The page is 1280 x 720 and the arena takes 1000 of its width.
    /// </summary>
    public sealed class CameraRig
    {
        public const float ArenaLeft = 140, ArenaTop = 82, ArenaWidth = 1000, ArenaHeight = 562.5f;
        private const float WorldPerPage = Stage.Width / ArenaWidth;

        private readonly Camera _camera;

        public CameraRig(Camera camera)
        {
            _camera = camera;
            _camera.orthographic = true;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Ui.Ink;
        }

        public void Update(float shake)
        {
            var tall = Mathf.Max(Ui.Height, Ui.Width / _camera.aspect);   // the same rule the pages follow
            _camera.orthographicSize = tall / 2 * WorldPerPage;
            var low = (ArenaTop + ArenaHeight / 2 - Ui.Height / 2) * WorldPerPage;
            var move = shake > 0 ? Random.insideUnitCircle * 2 : Vector2.zero;   // only the picture is random, the rules never see this
            _camera.transform.position = new Vector3(move.x, low + move.y, -10);
        }

        public Vector3 WorldUnder(Vector2 screenPoint) => _camera.ScreenToWorldPoint(new Vector3(screenPoint.x, screenPoint.y, 10));
    }
}
