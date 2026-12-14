
using UnityEngine;

public class SimulationRoot : MonoBehaviour
{
    public InputSnapshot inputSnapshot;
    public PlayerController playerController;

    private InputHistory inputHistory;

    private long tick;

    private void Awake()
    {
        inputHistory = new InputHistory();
        tick = 0;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F2))
        {
            inputHistory.DumpHistory();
        }
    }

    private void FixedUpdate()
    {
        tick++;
        InputFrame frame = inputSnapshot.ConsumeJumpLatched();
        inputHistory.Write(tick, frame);
        playerController.Step(frame);
        //if (frame.JumpDown)
        //{
        //    Debug.Log("tick:" + tick + "  moveX" + frame.moveX);
        //}
    }

}
