using UnityEngine;
using UnityEngine.InputSystem;

public sealed class MarineDemoController : MonoBehaviour
{
    public Material oceanMaterial;
    public Key wireframeKey = Key.Tab;
    public Key alternateWireframeKey = Key.F1;
    public bool wireframeEnabled;
    public bool showHelp = true;

    static readonly int WireframeEnabledId = Shader.PropertyToID("_WireframeEnabled");

    void OnEnable()
    {
        ApplyWireframeState();
    }

    void OnValidate()
    {
        ApplyWireframeState();
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && (WasPressedThisFrame(keyboard, wireframeKey) || WasPressedThisFrame(keyboard, alternateWireframeKey)))
        {
            wireframeEnabled = !wireframeEnabled;
        }

        ApplyWireframeState();
    }

    void OnGUI()
    {
        if (!showHelp)
            return;

        GUI.Label(new Rect(12f, 12f, 620f, 24f), "WASD mover | Raton mirar | Q/E subir-bajar | Shift rapido | Tab/F1 wireframe mar | Esc cursor");
        GUI.Label(new Rect(12f, 34f, 240f, 24f), $"Wireframe mar: {(wireframeEnabled ? "ON" : "OFF")}");
    }

    void ApplyWireframeState()
    {
        if (oceanMaterial != null)
            oceanMaterial.SetFloat(WireframeEnabledId, wireframeEnabled ? 1f : 0f);
    }

    static bool WasPressedThisFrame(Keyboard keyboard, Key key)
    {
        return keyboard[key].wasPressedThisFrame;
    }
}
