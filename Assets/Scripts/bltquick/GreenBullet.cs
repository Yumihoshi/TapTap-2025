// 绿色弹幕
public class GreenBullet : BulletBase
{
    public override void Recycle()
    {
        BulletPoolManager.Instance.ReturnGreenBullet(this);
    }
}