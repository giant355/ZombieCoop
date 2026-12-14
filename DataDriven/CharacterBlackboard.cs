using UnityEngine;

[System.Serializable]
public class CharacterBlackboard
{
    public MovementData Movement = new();
    public AimData Aim = new();
    public WeaponData Weapon = new();
    public HealthData Health = new();
}

[System.Serializable]
public class MovementData
{
    public const float walkSpeed = 2f;
    public const float crouchSpeed = 1.05f;
    public const float runSpeed = 4.2f;
    public const float jumpHeight = 1.5f;

    public Vector2 moveInput;
    public bool jumpPending;
    public Vector3 position;
    public Vector3 controllerWorldVelocity;

    public float fallSpeed;
    public bool isCrouching;
    public bool isRunning;
    public bool isGrounded;
    public bool wantsCrouch;
    public bool wantsRun;
    public bool justLanded;
}

[System.Serializable]
public class AimData
{
    [Range(-85, 85)] public float AimPitch;

    [Range(-85, 85)] public float AimYaw;
    public float mouseX;
    public float mouseY;
    public float viewYaw;
    public float modelYaw;

    [Range(-1, 1)] public int TurnInPlace;
}

[System.Serializable]
public class WeaponData
{
    public int ammoInMagazine;
    public int reserveAmmo;

    public bool reloadPending;
    public float reloadRemaining;
    public bool isReloading => reloadRemaining > 0f;
}

[System.Serializable]
public class HealthData
{
    public bool IsDead;
    public float hp = 100;
}