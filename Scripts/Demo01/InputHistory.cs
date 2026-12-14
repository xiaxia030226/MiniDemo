using System.Text;
using UnityEngine;

public class InputHistory
{
    const int capacity = 300;

    InputFrame[] history = new InputFrame[capacity];
    int count;
    long latestTick;

    public int Count => count;
    public long LatestTick => latestTick;
    public long OldestTick => count == 0 ? latestTick : latestTick - (count - 1);

    public void Write(long tick, in InputFrame frame)
    {
        history[(int)(tick % capacity)] = frame;

        if (count < capacity)
        {
            count++;
        }
        latestTick = tick;
    }

    public bool TryGet(long tick, out InputFrame frame)
    {
        if (count == 0 || tick > latestTick || tick < OldestTick)
        {
            frame = default;
            return false;
        }

        frame = history[(int)(tick % capacity)];
        return true;
    }

    public void Clear()
    {
        count = 0;
        latestTick = 0;
    }

    public void DumpHistory()
    {
        var sb = new StringBuilder(640);
        sb.Append("[Dump] count=").Append(count)
          .Append(" oldest=").Append(OldestTick)
          .Append(" latest=").Append(latestTick);

        if (count == 0)
        {
            Debug.Log(sb.Append(" (empty)").ToString());
            return;
        }

        sb.Append("\nmoveX: ");
        int miss = 0;
        for (long t = OldestTick; t <= latestTick; t++)
        {
            if (!TryGet(t, out InputFrame f))
            {
                sb.Append('?');
                miss++;
                continue;
            }

            sb.Append(f.moveX > 0 ? '+' : f.moveX < 0 ? '-' : '.');
        }

        sb.Append("\njump : ");
        for (long t = OldestTick; t <= latestTick; t++)
        {
            if (!TryGet(t, out InputFrame f))
            {
                sb.Append('?');
                continue;
            }

            sb.Append(f.JumpDown ? '^' : '.');
        }

        sb.Append("\nmiss=").Append(miss);
        Debug.Log(sb.ToString());
    }

}
