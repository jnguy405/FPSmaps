using UnityEngine;
using UnityEngine.InputSystem;

// basic FPS movement: WASD, Shift sprint, Space jump, mouse look
// click to lock the cursor, Esc opens the pause menu (which releases it)
[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("References")]
    public Transform cameraPivot;

    [Header("Movement")]
    public float walkSpeed = 5f;
    public float sprintSpeed = 8f;
    public float jumpHeight = 1.2f;
    public float gravity = -20f;

    [Header("Look")]
    [Tooltip("Degrees per pixel of mouse movement.")]
    public float mouseSensitivity = 0.1f;
    [Range(0f, 90f)] public float maxPitch = 85f;

    [Header("Safety")]
    [Tooltip("Respawn at the start position if the player falls below this height.")]
    public float killHeight = -20f;

    [Header("Footsteps")]
    [Tooltip("Distance walked between steps. Clips come from the map's footstep slot for the current floor.")]
    public float stepDistance = 2f;
    [Tooltip("Distance between steps while sprinting, a longer stride.")]
    public float sprintStepDistance = 2.6f;
    [Range(0f, 1f)] public float footstepVolume = 0.6f;

    CharacterController controller;
    AudioSource footstepSource;
    baseMap map;
    float stepTravel;   // distance walked since the last step
    float airTime;      // time off the ground, so small drops like a spawn don't play a landing step
    Vector3 velocity;   // only y is used, horizontal speed comes straight from input each frame
    float pitch;        // camera up/down angle, kept separately so it can be clamped
    Vector3 spawnPosition;
    Quaternion spawnRotation;
    bool inputEnabled = true;   // off while a menu has the mouse

// AI-assisted (Claude), WebGL input softlock fix
// prompt: "In my Unity WebGL build, WASD stops working after I click to lock the cursor. Why, and how do I fix it?"
// response: pointer lock blurs the tab and the Input System disables the keyboard on focus loss, so set
// backgroundBehavior to IgnoreFocus and runInBackground before the scene loads
// clicking to lock the pointer briefly blurs the browser tab, and by default the Input System
// disables the keyboard on focus loss and never turns it back on, so keep devices running regardless

#if UNITY_WEBGL && !UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void KeepInputOnFocusLoss()
    {
        Application.runInBackground = true;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
    }
#endif

    void Awake()
    {
        controller = GetComponent<CharacterController>();

        // fall back to a child camera if no pivot was assigned in the inspector
        if (cameraPivot == null)
        {
            var cam = GetComponentInChildren<Camera>();
            if (cam != null) cameraPivot = cam.transform;
        }

        // wherever the player starts is the default respawn point
        spawnPosition = transform.position;
        spawnRotation = transform.rotation;

        // 2D source, your own footsteps sound the same wherever the camera faces
        footstepSource = GetComponent<AudioSource>();
        if (footstepSource == null) footstepSource = gameObject.AddComponent<AudioSource>();
        footstepSource.playOnAwake = false;
        footstepSource.spatialBlend = 0f;
    }

    void Start()
    {
        SetCursorLocked(true);
        map = FindAnyObjectByType<baseMap>();
    }

    void Update()
    {
        // either can be null if the device isn't connected
        var kb = Keyboard.current;
        var mouse = Mouse.current;

        // with input off, still run Move with no keyboard so gravity keeps working
        if (!inputEnabled)
        {
            Move(null);
            return;
        }

        UpdateCursorLock(mouse);

        // only look around while the cursor is captured, so a free cursor can click the editor
        if (Cursor.lockState == CursorLockMode.Locked && mouse != null)
            Look(mouse.delta.ReadValue());
        Move(kb);

        // fell out of the map, put the player back at spawn
        if (transform.position.y < killHeight)
            Teleport(spawnPosition, spawnRotation);
    }

    // a left click recaptures the cursor if it got free (e.g. the editor took focus)
    // Esc belongs to the pause menu, which frees the cursor itself through SetInputEnabled
    void UpdateCursorLock(Mouse mouse)
    {
        if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            SetCursorLocked(true);
    }

    // menus call this to take the mouse (false) and give it back (true)
    public void SetInputEnabled(bool enabled)
    {
        inputEnabled = enabled;
        SetCursorLocked(enabled);
    }

    void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    void Look(Vector2 delta)
    {
        // mouse delta is already per-frame, so no deltaTime here
        // yaw turns the whole body so movement follows where you face
        transform.Rotate(Vector3.up, delta.x * mouseSensitivity, Space.Self);

        // pitch only tilts the camera, clamped so you can't flip over backwards
        pitch = Mathf.Clamp(pitch - delta.y * mouseSensitivity, -maxPitch, maxPitch);
        if (cameraPivot != null)
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    // WASD as a direction (x is strafe, y is forward/back), plus the sprint and jump keys
    static Vector2 ReadMoveInput(Keyboard kb, out bool sprint, out bool jump)
    {
        Vector2 input = Vector2.zero;
        sprint = false;
        jump = false;
        if (kb == null) return input;

        if (kb.wKey.isPressed) input.y += 1f;
        if (kb.sKey.isPressed) input.y -= 1f;
        if (kb.dKey.isPressed) input.x += 1f;
        if (kb.aKey.isPressed) input.x -= 1f;
        sprint = kb.leftShiftKey.isPressed;
        jump = kb.spaceKey.wasPressedThisFrame;

        // stops diagonals from being faster than straight movement
        return Vector2.ClampMagnitude(input, 1f);
    }

    void Move(Keyboard kb)
    {
        Vector2 input = ReadMoveInput(kb, out bool sprint, out bool jump);

        bool grounded = controller.isGrounded;
        if (grounded && velocity.y < 0f) velocity.y = -2f;   // keep snapped to the ground

        // v = sqrt(2gh) gives exactly jumpHeight of rise (gravity is negative, hence the -2)
        if (grounded && jump) velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
        velocity.y += gravity * Time.deltaTime;

        // input is relative to where the player faces
        float speed = sprint ? sprintSpeed : walkSpeed;
        Vector3 horizontal = (transform.right * input.x + transform.forward * input.y) * speed;

        // one Move call for walking and falling, so collisions are handled together
        controller.Move((horizontal + Vector3.up * velocity.y) * Time.deltaTime);
        UpdateFootsteps(sprint);
    }

    // a step every stride of real ground movement (so walking into a wall is silent), and one on landing
    void UpdateFootsteps(bool sprint)
    {
        if (!controller.isGrounded)
        {
            airTime += Time.deltaTime;
            return;
        }

        if (airTime > 0.25f)
        {
            PlayFootstep();
            stepTravel = 0f;
        }
        airTime = 0f;

        var v = controller.velocity;
        stepTravel += new Vector2(v.x, v.z).magnitude * Time.deltaTime;
        if (stepTravel >= (sprint ? sprintStepDistance : stepDistance))
        {
            PlayFootstep();
            stepTravel = 0f;
        }
    }

    // a random clip from the current floor's slot, with a little pitch change so repeats don't stand out
    void PlayFootstep()
    {
        var clips = map != null ? map.FootstepClips : null;
        if (clips == null || clips.Length == 0) return;
        var clip = clips[Random.Range(0, clips.Length)];
        if (clip == null) return;
        footstepSource.pitch = Random.Range(0.92f, 1.08f);
        footstepSource.PlayOneShot(clip, footstepVolume);
    }

    // moves the player instantly (the CharacterController must be disabled to set position)
    public void Teleport(Vector3 position, Quaternion rotation)
    {
        controller.enabled = false;
        transform.SetPositionAndRotation(position, rotation);
        controller.enabled = true;

        // drop any fall speed so the player doesn't slam into the floor on arrival
        // and skip the landing step, a teleport isn't a landing
        velocity = Vector3.zero;
        airTime = 0f;
        stepTravel = 0f;
    }

    // where killHeight respawns send the player
    public void SetSpawn(Vector3 position, Quaternion rotation)
    {
        spawnPosition = position;
        spawnRotation = rotation;
    }
}
