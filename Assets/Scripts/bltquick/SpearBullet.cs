using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 长矛弹幕
public class SpearBullet : BulletBase
{
    public override void Recycle()
    {
        BulletPoolManager.Instance.ReturnSpearBullet(this);
    }
}