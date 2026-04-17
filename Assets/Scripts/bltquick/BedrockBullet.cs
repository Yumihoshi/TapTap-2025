// 基岩弹幕
public class BedrockBullet : BulletBase
{
    public override void Recycle()
    {
        BulletPoolManager.Instance.ReturnBedrockBullet(this);
    }
}