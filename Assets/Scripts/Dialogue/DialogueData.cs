using System;
using UnityEngine;

namespace Unbreathe.Dialogue
{
    /// <summary>
    /// Expresiones faciales disponibles para los retratos pixel art de Karol.
    /// </summary>
    public enum KarolExpression
    {
        Neutral = 0,
        Feliz = 1,
        Enojada = 2,
        Triste = 3,
        Sorprendida = 4,
        Avergonzada = 5
    }

    [Serializable]
    public class DialogueLine
    {
        public string speakerName = "Karol";
        [TextArea(2, 4)]
        public string message;
        public KarolExpression expression = KarolExpression.Neutral;
        public AudioClip voiceAudio;

        public DialogueLine() { }

        public DialogueLine(string speakerName, string message, KarolExpression expression = KarolExpression.Neutral, AudioClip voiceAudio = null)
        {
            this.speakerName = speakerName;
            this.message = message;
            this.expression = expression;
            this.voiceAudio = voiceAudio;
        }
    }

    /// <summary>
    /// Estructura de datos para secuencias narrativas en UNBREATHE.
    /// </summary>
    [CreateAssetMenu(fileName = "NewDialogueData", menuName = "Unbreathe/Dialogue/Dialogue Data")]
    public class DialogueData : ScriptableObject
    {
        [Header("Contenido Narrativo")]
        public string sequenceTitle;
        public DialogueLine[] lines;
    }
}
