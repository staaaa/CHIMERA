using UnityEngine;
using TMPro;

public class Speedometer : MonoBehaviour
{
    [Tooltip("Przeciągnij tu Rigidbody swojego gracza")]
    [SerializeField] private Rigidbody playerRigidbody;
    
    [Tooltip("Przeciągnij tu swój obiekt tekstowy z UI")]
    [SerializeField] private TMP_Text speedText;

    void Update()
    {
        if (playerRigidbody != null && speedText != null)
        {
            Vector2 horizontalVelocity = new Vector2(playerRigidbody.linearVelocity.x, playerRigidbody.linearVelocity.z);
            float speed = horizontalVelocity.magnitude;
            speedText.text = "Speed: " + speed.ToString("F1");
        }
    }
}