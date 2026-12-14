
using UnityEngine;

public class PlayerController : MonoBehaviour
{

    private kinematicBody body;

    private void Awake()
    {
        body = new kinematicBody();
        body.position = transform.position;
    }

    public void Step(InputFrame frame)
    {
        body.Step(frame);
        transform.position = body.position;
    }

}
