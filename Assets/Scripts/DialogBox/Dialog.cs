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

        private List<string> lines;
        private int currentLine = 0;
        private int currentChar = 0;

        private void Awake()
        {
            DialogData data = JsonUtility.FromJson<DialogData>(json.text);
            lines = data.lines;
        }

        public string GetNextLine()
        {
            if (currentLine >= lines.Count) return null;

            currentChar = 0;
            return lines[currentLine++];
        }
    }
}