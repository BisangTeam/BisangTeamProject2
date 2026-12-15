    using System;
    using Seonho._09.SO.Scripts;
    using TMPro;
    using UnityEditor.Animations;
    using UnityEngine;

    namespace Seonho._01.Scripts.Programming
    {
        public class DocumentText : MonoBehaviour, IHadText
        {
            [SerializeField] private TextMeshProUGUI _textUI;
            public string _text;

            public void ClosDocument()
            {
                TextUpdate(null);
                gameObject.SetActive(false);
            }
            
            public void TextUpdate(string text)
            {
                try
                {
                    _textUI.text = _text;
                }
                catch (NullReferenceException e)
                {
                    Debug.LogException(e);
                }
            }
        }
    }
