using UnityEngine;

/// <summary>Options of the player, kept between runs of the game. Progress is not saved anywhere.</summary>
public static class GameSettings
{
    public const string SensitivityKey = "MouseSensitivity";
    public const float MinSensitivity = 0.1f;
    public const float MaxSensitivity = 3f;

    private static float? _mouseSensitivity;

    /// <summary>Multiplies the sensitivity set in CameraController, 1 changes nothing.</summary>
    public static float MouseSensitivity
    {
        get
        {
            _mouseSensitivity ??= PlayerPrefs.GetFloat(SensitivityKey, 1f);
            return _mouseSensitivity.Value;
        }
        set
        {
            _mouseSensitivity = Mathf.Clamp(value, MinSensitivity, MaxSensitivity);
            PlayerPrefs.SetFloat(SensitivityKey, _mouseSensitivity.Value);
        }
    }
}
