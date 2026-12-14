using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.VirtualTexturing;

public class CharacterManager : MonoBehaviour
{
    [SerializeField] private readonly CharacterBlackboard bb = new();
    public CharacterBlackboard BB { get => bb; }
    public InputCollector InputCollector { get; } = new();
    [SerializeField]private CharacterSystem[] characterSystems;

    
    // Start is called before the first frame update
    private void Awake()
    {
        foreach (var system in characterSystems)
        {
            system.Initialize(bb);
        }
    }

    /// <summary>
    ///快照执行Process()（此操作会使得黑板数据改变）, 各个系统依次执行Advance()
    /// </summary>
    public void Simulate(InputSnapshot inputSnapshot, float dt)
    {
        inputSnapshot.Process(bb);

        foreach (var system in characterSystems)
        {
            system.Advance(dt);
        }
    }

    /// <summary>仅更新角色表现，不执行游戏逻辑模拟。</summary>
    public void AdvancePresentation(float dt)
    {
        foreach (var system in characterSystems)
        {
            if (system is CharacterPresentationSystem)
                system.Advance(dt);
        }
    }
}
