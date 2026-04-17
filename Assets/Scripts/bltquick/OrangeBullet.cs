// 橙色弹幕
public class OrangeBullet : BulletBase
{
    public override void Recycle()
    {
        BulletPoolManager.Instance.ReturnOrangeBullet(this);
    }
}