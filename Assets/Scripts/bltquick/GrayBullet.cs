// 灰色弹幕
public class GrayBullet : BulletBase
{
    public override void Recycle()
    {
        BulletPoolManager.Instance.ReturnGrayBullet(this);
    }
}
