using UnityEngine;

namespace Synaptrace.Presentation
{
    [RequireComponent(typeof(Camera))]
    public sealed class PixelSnapCamera : MonoBehaviour
    {
        [SerializeField, Min(1)] private int pixelsPerUnit = 18;
        private Vector3 logicalPosition;
        private bool snappedForRender;

        private void OnPreCull()
        {
            if (snappedForRender)
            {
                return;
            }

            logicalPosition = transform.position;
            transform.position = SnapPosition(logicalPosition, pixelsPerUnit);
            snappedForRender = true;
        }

        private void OnPostRender()
        {
            RestoreLogicalPosition();
        }

        private void OnDisable()
        {
            RestoreLogicalPosition();
        }

        public static Vector3 SnapPosition(Vector3 position, int requestedPixelsPerUnit)
        {
            float step = 1f / Mathf.Max(1, requestedPixelsPerUnit);
            position.x = Mathf.Round(position.x / step) * step;
            position.y = Mathf.Round(position.y / step) * step;
            return position;
        }

        private void RestoreLogicalPosition()
        {
            if (!snappedForRender)
            {
                return;
            }

            transform.position = logicalPosition;
            snappedForRender = false;
        }
    }
}
