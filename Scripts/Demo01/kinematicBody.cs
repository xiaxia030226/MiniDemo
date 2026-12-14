
using UnityEngine;

public class kinematicBody
{
    public Vector2 position;
    public Vector2 velocity;

    private readonly int mask = LayerMask.GetMask("StaticWorld");
    private RaycastHit2D[] hits = new RaycastHit2D[8];


    public void Step(InputFrame frame)
    {
        velocity.x = frame.moveX * MovementConfig.runSpeed;
        velocity.y = Mathf.Max(velocity.y - MovementConfig.gravity * MovementConfig.dt, -1 * MovementConfig.maxFall);

        Vector2 dirX = velocity.x > 0 ? Vector2.right : Vector2.left;
        float dx = Mathf.Abs(velocity.x * MovementConfig.dt);
        RaycastHit2D hitX = Cast(dirX, dx);
        if (hitX != default)
        {
            float move = Mathf.Max(hitX.distance - MovementConfig.skin, 0);
            position.x += Mathf.Sign(velocity.x) * move;
            velocity.x = 0;
        }
        else
        {
            position.x += velocity.x * MovementConfig.dt;
        }

        Vector2 diry = velocity.y >0? Vector2.up : Vector2.down;
        float dy = Mathf.Abs(velocity.y * MovementConfig.dt);
        RaycastHit2D hitY = Cast(diry, dy);
        if(hitY != default)
        {
            float move = Mathf.Max(hitY.distance - MovementConfig.skin, 0);
            position.y += Mathf.Sign(velocity.y) * move;
            velocity.y = 0;
        }
        else
        {
            position.y += velocity.y * MovementConfig.dt;
        }
      
    }


    /// <summary>
    /// 从position向dir方向发射长度为dist的射线，返回第一个碰到的参数
    /// </summary>
    /// <param name="dir"></param>
    /// <param name="dist"></param>
    /// <returns></returns>
    public RaycastHit2D Cast(Vector2 dir, float dist)
    {
        RaycastHit2D result = default;
        Vector2 size = new Vector2(MovementConfig.halfWidth*2, MovementConfig.halfHeight*2);

        int n = Physics2D.BoxCastNonAlloc(position, size, 0, dir, hits, dist, mask);

        float minDistance = float.MaxValue;

        for(int i = 0; i < n; i++)
        {
            RaycastHit2D hit = hits[i];
            if(hit.distance < minDistance)
            {
                minDistance = hit.distance;
                result = hit;
            }
        }

        return result;
    }

}
