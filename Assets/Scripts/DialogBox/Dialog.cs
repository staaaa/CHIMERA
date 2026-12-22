using System;
using System.Collections.Generic;
using UnityEngine;

namespace DialogBox
{

    public class Dialog : MonoBehaviour
    {
        [Serializable]
        private class DialogData
        {
            public List<string> lines;
        }
        
        [SerializeField] private TextAsset json;

        private List<string> _lines;
        private int _currentLine = 0;

        private void Awake()
        {
            DialogData data = JsonUtility.FromJson<DialogData>(json.text);
            _lines = data.lines;
        }

        public void Restart()
        {
            _currentLine = 0;
        }

        public string GetNextLine()
        {
            if (_currentLine >= _lines.Count) return null;
            return _lines[_currentLine++];
        }
    }
}