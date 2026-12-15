using System.IO;
using UnityEngine;

namespace Seonho._01.Scripts.Programming
{
    public class GetFileText : MonoBehaviour
    {
        [SerializeField] private DocumentText _documentText;
        [SerializeField] private string path;
        
        public void GetText()
        {
            _documentText.TextUpdate(File.ReadAllText(path));
        }
    }
}
