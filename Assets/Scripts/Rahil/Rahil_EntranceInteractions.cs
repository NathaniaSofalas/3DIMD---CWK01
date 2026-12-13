// Rahil_EntranceInteractions.cs
// Author: Rahil Mubarak (w2182390) - Group 04, 3DIMD CW2 LEGO Zoo
// AI code assistance used, see my individual report.
//
// Interactions for the zoo entrance (Rahil_LEGOZooEntrance):
//   - Ticket booth: press E near the booth to buy a ticket (prompt, chime, seller jumps)
//   - Gates stay shut until you have a ticket, then open when you walk up
//   - Flags on the towers wave
// Adds itself to the entrance when the scene loads.
//
// References:
//   Quaternion.Slerp            https://docs.unity3d.com/ScriptReference/Quaternion.Slerp.html
//   Mathf.SmoothStep            https://docs.unity3d.com/ScriptReference/Mathf.SmoothStep.html
//   RuntimeInitializeOnLoadMethod https://docs.unity3d.com/ScriptReference/RuntimeInitializeOnLoadMethodAttribute.html
//   AudioClip.Create            https://docs.unity3d.com/ScriptReference/AudioClip.Create.html
//   uGUI Text / CanvasScaler    https://docs.unity3d.com/Packages/com.unity.ugui@2.0/manual/index.html

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Rahil_EntranceInteractions : MonoBehaviour
{
    const string EntranceName = "Rahil_LEGOZooEntrance";
    const float OriginalGateWidth = 12.8f; // distance between the two gate hinges in the original LEGO build

    [Header("Distances (in original LEGO-build metres, scaled to the model automatically)")]
    public float boothRange = 7f;
    public float gateOpenRange = 12f;
    public float gateCloseRange = 16f;

    [Header("Animation")]
    public float gateSpeed = 0.8f;       // fraction of the swing per second
    public float flagWaveAngle = 12f;    // degrees either side
    public float flagWaveSpeed = 2.2f;
    public KeyCode buyKey = KeyCode.E;

    struct WavingFlag
    {
        public Transform flag;
        public Vector3 pivot, basePos;
        public Quaternion baseRot;
        public float phase;
    }

    Transform player, gateLeft, gateRight, booth, seller;
    Quaternion leftOpen, leftClosed, rightOpen, rightClosed;
    readonly List<WavingFlag> flags = new();
    float scale = 1f;
    float gateT;                 // 0 = closed, 1 = open
    bool hasTicket, welcomed;
    Vector3 sellerBase;
    float sellerJumpStart = -10f;

    GameObject promptPanel, ticketBadge;
    Text promptText;
    string message;
    float messageUntil;
    AudioSource audioSource;
    AudioClip chime;

    // Adds this component to the entrance whenever a scene that contains it is loaded.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AttachOnLoad()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Attach();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Attach();

    static void Attach()
    {
        var entrance = GameObject.Find(EntranceName);
        if (entrance != null && entrance.GetComponent<Rahil_EntranceInteractions>() == null)
            entrance.AddComponent<Rahil_EntranceInteractions>();
    }

    void Start()
    {
        gateLeft = FindPart("gateleafleft");
        gateRight = FindPart("gateleafright");
        booth = FindPart("signtickets");
        seller = FindPart("ticketseller");

        var fps = FindFirstObjectByType<FirstPersonController>();
        player = fps != null ? fps.transform : Camera.main != null ? Camera.main.transform : null;

        if (gateLeft != null && gateRight != null)
        {
            // Work out how big the model is in this scene so the distances above still make sense.
            scale = Vector3.Distance(gateLeft.position, gateRight.position) / OriginalGateWidth;
            leftOpen = gateLeft.localRotation;
            rightOpen = gateRight.localRotation;
            leftClosed = Closed(leftOpen);
            rightClosed = Closed(rightOpen);
            gateLeft.localRotation = leftClosed;
            gateRight.localRotation = rightClosed;

            var r = gateLeft.GetComponentInChildren<Renderer>();
            if (r != null && r.isPartOfStaticBatch)
                Debug.LogWarning("Rahil_EntranceInteractions: the gates are static-batched, so they cannot move. " +
                                 "Untick 'Batching Static' on Rahil_LEGOZooEntrance.");
        }
        else Debug.LogWarning("Rahil_EntranceInteractions: gate leaves not found on " + name);

        if (seller != null) sellerBase = seller.position;
        CollectFlags(transform);
        BuildUI();
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        chime = MakeChime();
    }

    void Update()
    {
        AnimateFlags();
        AnimateSeller();
        if (player == null || gateLeft == null || gateRight == null) return;

        if (Time.timeScale == 0f) { ShowPrompt(null); return; } // paused

        Vector3 gateCentre = (gateLeft.position + gateRight.position) / 2f;
        float gateDist = FlatDistance(player.position, gateCentre);
        bool nearBooth = booth != null && FlatDistance(player.position, booth.position) < boothRange * scale;

        if (nearBooth && !hasTicket && Input.GetKeyDown(buyKey)) BuyTicket();

        // Gate opens only with a ticket; a bigger close range stops it flickering at the edge.
        float range = (gateT > 0.5f ? gateCloseRange : gateOpenRange) * scale;
        bool open = hasTicket && gateDist < range;
        if (open && !welcomed) { welcomed = true; Flash("Welcome to the LEGO Zoo!"); }

        gateT = Mathf.MoveTowards(gateT, open ? 1f : 0f, gateSpeed * Time.deltaTime);
        float eased = Mathf.SmoothStep(0f, 1f, gateT);
        gateLeft.localRotation = Quaternion.Slerp(leftClosed, leftOpen, eased);
        gateRight.localRotation = Quaternion.Slerp(rightClosed, rightOpen, eased);

        if (Time.time < messageUntil) ShowPrompt(message);
        else if (nearBooth && !hasTicket) ShowPrompt($"Press {buyKey} to buy a ticket");
        else if (!hasTicket && gateDist < gateOpenRange * scale) ShowPrompt("The gates are locked. Buy a ticket at the ticket booth first!");
        else ShowPrompt(null);
    }

    void BuyTicket()
    {
        hasTicket = true;
        ticketBadge.SetActive(true);
        sellerJumpStart = Time.time;
        audioSource.PlayOneShot(chime);
        Flash("Ticket bought! Head to the gates.");
    }

    // ---------------------------------------------------------------- animation

    // The seller bounces a few times, getting lower each bounce.
    void AnimateSeller()
    {
        if (seller == null) return;
        float t = Time.time - sellerJumpStart;
        float height = t < 1.2f ? Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2.5f)) * 0.6f * scale * (1f - t / 1.2f) : 0f;
        seller.position = sellerBase + Vector3.up * height;
    }

    // Each flag swings around its pole, with a faster flutter on top of the slow sway.
    void AnimateFlags()
    {
        float t = Time.time * flagWaveSpeed;
        foreach (var f in flags)
        {
            float angle = Mathf.Sin(t + f.phase) * flagWaveAngle + Mathf.Sin(t * 2.7f + f.phase) * flagWaveAngle * 0.3f;
            var rot = Quaternion.AngleAxis(angle, Vector3.up);
            f.flag.localPosition = f.pivot + rot * (f.basePos - f.pivot);
            f.flag.localRotation = rot * f.baseRot;
        }
    }

    // A flag and its pole share a parent (the tower); the flag swings around the pole's base point.
    void CollectFlags(Transform t)
    {
        foreach (Transform child in t)
        {
            string n = Normalise(child.name);
            if (n.StartsWith("flag") && !n.StartsWith("flagpole"))
            {
                foreach (Transform sibling in child.parent)
                {
                    if (!Normalise(sibling.name).StartsWith("flagpole")) continue;
                    flags.Add(new WavingFlag
                    {
                        flag = child,
                        pivot = new Vector3(sibling.localPosition.x, child.localPosition.y, sibling.localPosition.z),
                        basePos = child.localPosition,
                        baseRot = child.localRotation,
                        phase = flags.Count * 1.7f,
                    });
                    break;
                }
            }
            CollectFlags(child);
        }
    }

    // The model stores the gates open; closed is the same rotation with the swing (Y angle) removed.
    static Quaternion Closed(Quaternion open)
    {
        var e = open.eulerAngles;
        return Quaternion.Euler(e.x, 0f, e.z);
    }

    // ---------------------------------------------------------------- UI and sound

    void BuildUI()
    {
        var canvasGo = new GameObject("Rahil_EntranceUI", typeof(Canvas), typeof(CanvasScaler));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        promptPanel = Panel(canvasGo.transform, new Vector2(0.5f, 0f), new Vector2(0, 140), new Vector2(1000, 90), new Color(0f, 0f, 0f, 0.65f));
        promptText = Label(promptPanel.transform, 36, Color.white);
        promptPanel.SetActive(false);

        ticketBadge = Panel(canvasGo.transform, new Vector2(0f, 1f), new Vector2(170, -60), new Vector2(280, 70), new Color(0.95f, 0.8f, 0.2f, 0.95f));
        Label(ticketBadge.transform, 32, new Color(0.6f, 0.05f, 0.05f)).text = "ZOO TICKET";
        ticketBadge.SetActive(false);
    }

    static GameObject Panel(Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color colour)
    {
        var go = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        go.GetComponent<Image>().color = colour;
        return go;
    }

    static Text Label(Transform parent, int size, Color colour)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var text = go.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.color = colour;
        text.alignment = TextAnchor.MiddleCenter;
        return text;
    }

    void ShowPrompt(string text)
    {
        bool show = !string.IsNullOrEmpty(text);
        if (promptPanel.activeSelf != show) promptPanel.SetActive(show);
        if (show) promptText.text = text;
    }

    void Flash(string text)
    {
        message = text;
        messageUntil = Time.time + 3f;
    }

    // Two-note "ding-dong" generated in code, so no audio file is needed.
    static AudioClip MakeChime()
    {
        const int rate = 44100;
        int samples = (int)(rate * 0.7f);
        var data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / rate;
            bool first = t < 0.2f;
            float freq = first ? 880f : 1318.5f;
            float local = first ? t : t - 0.2f;
            data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-6f * local) * 0.4f;
        }
        var clip = AudioClip.Create("Rahil_TicketChime", samples, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // ---------------------------------------------------------------- helpers

    // Finds a child part by name, ignoring case, spaces and punctuation ("Gate Leaf Left" = "Gate_Leaf_Left").
    Transform FindPart(string normalisedName)
    {
        var stack = new Stack<Transform>();
        stack.Push(transform);
        while (stack.Count > 0)
        {
            var t = stack.Pop();
            if (Normalise(t.name) == normalisedName) return t;
            foreach (Transform child in t) stack.Push(child);
        }
        return null;
    }

    static string Normalise(string s)
    {
        var chars = new List<char>(s.Length);
        foreach (char c in s) if (char.IsLetterOrDigit(c)) chars.Add(char.ToLowerInvariant(c));
        return new string(chars.ToArray());
    }

    static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = b.y = 0f;
        return Vector3.Distance(a, b);
    }
}
