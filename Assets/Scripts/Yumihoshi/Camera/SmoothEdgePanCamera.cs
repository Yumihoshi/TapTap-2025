using Cinemachine;
using DG.Tweening;
using UnityEngine;

namespace Yumihoshi.Camera
{
    public class SmoothEdgePanCamera : MonoBehaviour
    {
        [Header("平滑边缘探查设置")] public float panSpeed = 5f;
        public float edgeSize = 50f;
        public float maxPanDistance = 5f;
        public float smoothTime = 0.3f;
        [Header("DOTween设置")] public Ease easeType = Ease.OutQuad;

        private CinemachineVirtualCamera _virtualCamera;
        private Transform _player;
        private Vector3 _originalFollowOffset;
        private Vector3 _targetOffset;
        private Tweener _offsetTweener;
        private CinemachineFramingTransposer _framingTransposer;

        private void Start()
        {
            _virtualCamera = GetComponent<CinemachineVirtualCamera>();
            _player = _virtualCamera.Follow;

            _framingTransposer = _virtualCamera
                .GetCinemachineComponent<CinemachineFramingTransposer>();
            if (_framingTransposer != null)
            {
                _originalFollowOffset =
                    _framingTransposer.m_TrackedObjectOffset;
                _targetOffset = _originalFollowOffset;
            }
        }

        private void LateUpdate()
        {
            HandleEdgePan();
        }

        private void HandleEdgePan()
        {
            Vector3 mousePosition = Input.mousePosition;
            Vector3 desiredOffset = CalculateDesiredOffset(mousePosition);
            Vector3 newTargetOffset = ClampOffset(desiredOffset);

            // 只有当目标偏移发生变化时才创建新的补间
            if (Vector3.Distance(_targetOffset, newTargetOffset) > 0.01f)
            {
                _targetOffset = newTargetOffset;
                ApplySmoothOffset();
            }
        }

        private Vector3 CalculateDesiredOffset(Vector3 mousePos)
        {
            Vector3 offset = Vector3.zero;

            // 使用指数增长函数使边缘探查更自然
            var horizontalFactor = 0f;
            var verticalFactor = 0f;

            // 水平方向
            if (mousePos.x <= edgeSize)
            {
                horizontalFactor = Mathf.Pow(1f - mousePos.x / edgeSize, 2f);
                offset.x = -horizontalFactor;
            }
            else if (mousePos.x >= Screen.width - edgeSize)
            {
                horizontalFactor =
                    Mathf.Pow(
                        (mousePos.x - (Screen.width - edgeSize)) / edgeSize,
                        2f);
                offset.x = horizontalFactor;
            }

            // 垂直方向
            if (mousePos.y <= edgeSize)
            {
                verticalFactor = Mathf.Pow(1f - mousePos.y / edgeSize, 2f);
                offset.y = -verticalFactor;
            }
            else if (mousePos.y >= Screen.height - edgeSize)
            {
                verticalFactor =
                    Mathf.Pow(
                        (mousePos.y - (Screen.height - edgeSize)) / edgeSize,
                        2f);
                offset.y = verticalFactor;
            }

            return _originalFollowOffset + offset * maxPanDistance;
        }

        private Vector3 ClampOffset(Vector3 offset)
        {
            offset.x = Mathf.Clamp(offset.x,
                _originalFollowOffset.x - maxPanDistance,
                _originalFollowOffset.x + maxPanDistance);
            offset.y = Mathf.Clamp(offset.y,
                _originalFollowOffset.y - maxPanDistance,
                _originalFollowOffset.y + maxPanDistance);

            return offset;
        }

        private void ApplySmoothOffset()
        {
            if (!_framingTransposer) return;

            // 杀死之前的补间动画
            _offsetTweener?.Kill();

            // 创建新的DOTween补间动画
            _offsetTweener = DOTween.To(
                () => _framingTransposer.m_TrackedObjectOffset,
                x => _framingTransposer.m_TrackedObjectOffset = x,
                _targetOffset,
                smoothTime
            ).SetEase(easeType);
        }

        private void OnDestroy()
        {
            // 清理补间动画
            _offsetTweener?.Kill();
        }
    }
}
