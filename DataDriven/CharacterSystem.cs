using UnityEngine;

public abstract class CharacterSystem:MonoBehaviour
{
    protected CharacterBlackboard bb;

    public virtual void Initialize(CharacterBlackboard bb) 
    {
        this.bb = bb;
    }

    public abstract void Advance(float dt);

}