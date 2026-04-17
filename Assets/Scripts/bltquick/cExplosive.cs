using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class cExplosive : MonoBehaviour
{
    [SerializeField] private SubtitleManager subtitleManager;
    
    public void OnPlayerAttackWeak()
    {
        // 当玩家攻击力不足时
        subtitleManager.ShowFistSubtitle();
    }

    public void OnPlayerHitBedrock()
    {
        // 当玩家打到基岩时
        subtitleManager.ShowBedrockSubtitle();
    }
}
