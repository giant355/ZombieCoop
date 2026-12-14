using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WeaponSystem : CharacterSystem
{
    [SerializeField] private float reloadDuration = 2.5f;
    [SerializeField, Min(1)] private int magazineCapacity = 30;

    public override void Advance(float dt)
    {
        var weapon = bb.Weapon;
        bool requested = weapon.reloadPending;
        weapon.reloadPending = false;

        if (weapon.isReloading)
        {
            weapon.reloadRemaining = Mathf.Max(0f, weapon.reloadRemaining - dt);
            if (weapon.reloadRemaining > 0f) return;

            int rounds = Mathf.Max(0, Mathf.Min(magazineCapacity - weapon.ammoInMagazine, weapon.reserveAmmo));
            weapon.ammoInMagazine += rounds;
            weapon.reserveAmmo -= rounds;
            return;
        }

        if (requested && weapon.ammoInMagazine < magazineCapacity && weapon.reserveAmmo > 0)
            weapon.reloadRemaining = reloadDuration;
    }
}
