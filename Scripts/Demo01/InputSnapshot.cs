using UnityEngine;

public class InputSnapshot : MonoBehaviour
{

    bool jumpLatched;
    bool rewindLatched;

    float moveXSampled;
    bool jumpSampled;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            jumpLatched = true;
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            rewindLatched = true;
        }

        moveXSampled = Input.GetAxisRaw("Horizontal");
        jumpSampled = Input.GetKey(KeyCode.Space);

    }

    public InputFrame ConsumeJumpLatched()
    {
        InputFrame inputFrame = new InputFrame();

        if(moveXSampled > 0)
        {
            inputFrame.moveX = 1;
        }else if(moveXSampled < 0)
        {
            inputFrame.moveX = -1;
        }
        else
        {
            inputFrame.moveX = 0;
        }

        if (jumpSampled)
        {
            if (jumpLatched)
            {
                inputFrame.flags = 1;
            }
            else
            {
                inputFrame.flags = 2;
            }
        }
        else
        {
            inputFrame.flags = 0;
        }

        jumpLatched = false;

        return inputFrame;
    }

    public bool ConsumeRewindLatched()
    {
        bool result = false;
        result = rewindLatched;
        rewindLatched = false;
        return result;
    }

    public void Reset()
    {
        jumpLatched = false;
        rewindLatched = false;
        moveXSampled = 0;
        jumpSampled = false;
    }

}
