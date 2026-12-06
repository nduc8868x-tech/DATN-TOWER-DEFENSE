using UnityEngine;

// Screen-plane ballistics: ground motion and altitude are distinct; z is rendering depth only.
public readonly struct BallisticFlight
{
    public readonly Vector3 Start, End, GroundStart, InitialVelocity;
    public readonly float Duration, Gravity;
    public BallisticFlight(Vector3 start, Vector3 groundStart, Vector3 end, float duration, float apex)
    {
        Start=start;GroundStart=groundStart;End=end;Duration=Mathf.Max(.04f,duration);
        float lift=Mathf.Max(.01f,apex)+Mathf.Max(0,start.y-end.y)*.25f;
        Gravity=8f*lift/(Duration*Duration);
        InitialVelocity=(end-start)/Duration+Vector3.up*(.5f*Gravity*Duration);
    }
    public Vector3 Position(float elapsed)
    {
        if(elapsed>=Duration)return End;
        float t=Mathf.Clamp(elapsed,0,Duration);
        return Start+InitialVelocity*t+Vector3.down*(.5f*Gravity*t*t);
    }
    public Vector3 Velocity(float elapsed)=>InitialVelocity+Vector3.down*(Gravity*Mathf.Clamp(elapsed,0,Duration));
    public Vector3 GroundPosition(float elapsed)=>Vector3.Lerp(GroundStart,End,Mathf.Clamp01(elapsed/Duration));
    public float Height(float elapsed)=>Mathf.Max(0,Position(elapsed).y-GroundPosition(elapsed).y);
    public static Vector3 Aim(EnemyHandle target,Vector3 muzzle,float speed,out float duration)
    {
        Vector3 point=target.Position;
        var movement=target.Target!=null?target.Target.GetComponent<EnemyMovement>():null;
        duration=Mathf.Max(.04f,Vector2.Distance(muzzle,point)/speed);
        // Fixed-point interception follows the authored spline, including bends. Never steers after release.
        for(int i=0;i<12;i++)
        {
            point=movement!=null?movement.PredictPosition(duration):target.Position;
            duration=Mathf.Max(.04f,Vector2.Distance(muzzle,point)/speed);
        }
        point.z=muzzle.z;return point;
    }
}
