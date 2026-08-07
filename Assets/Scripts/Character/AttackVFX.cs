using UnityEngine;
using UnityEngine.UI;

namespace Character.Combat
{
    [RequireComponent(typeof(RawImage))]
    public class AttackVFX : MonoBehaviour
    {
        [Header("Sprite Sheet Settings")]
        public int columns = 5;
        public int rows = 2;
        public float frameRate = 20f;

        private RawImage _image;
        private float _timer;
        private int _currentFrame;
        private int _totalFrames;
        private bool _mirrored;

        public void Init(bool mirror)
        {
            _mirrored = mirror;
            if (_mirrored)
            {
                // Flip horizontally via RectTransform scale
                var rt = GetComponent<RectTransform>();
                rt.localScale = new Vector3(-rt.localScale.x, rt.localScale.y, rt.localScale.z);
            }
        }

        void Awake()
        {
            _image = GetComponent<RawImage>();
            _totalFrames = columns * rows;
            UpdateUV();
        }

        void Update()
        {
            _timer += Time.deltaTime;
            if (_timer >= 1f / frameRate)
            {
                _timer -= 1f / frameRate;
                _currentFrame++;

                if (_currentFrame >= _totalFrames)
                {
                    Destroy(gameObject);
                    return;
                }
                UpdateUV();
            }
        }

        private void UpdateUV()
        {
            float w = 1f / columns;
            float h = 1f / rows;
            int x = _currentFrame % columns;
            int y = _currentFrame / columns;
            _image.uvRect = new Rect(x * w, 1f - h - y * h, w, h);
        }
    }
}