using UnityEngine;

public class LocalSimulationDriver : MonoBehaviour
{
    private readonly InputCollector collector = new InputCollector();
    private LocalPlayerInput input;
    private CharacterManager character;

    private void Awake()
    {
        input = GetComponent<LocalPlayerInput>();
        character = GetComponent<CharacterManager>();
        input.Initialize(collector);
    }

    private void Update()
    {
        input.CaptureInput();
        character.Simulate(collector.Collect(), Time.deltaTime);
    }
}