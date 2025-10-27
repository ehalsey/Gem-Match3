using Rimaethon.Scripts.Managers;
using UnityEngine;

namespace Scripts
{
    public class LightGrassUnderLayBoardItem:UnderlayBoardItem
    {

        public override void OnExplode()
        {
            if(IsExploding)
                return;
            _isExploding= true;
            int random = Random.Range(0, 1);
            EventManager.Instance.Broadcast(GameEvents.AddActionToHandle,_position,_itemID,0);
            if (AudioManager.Instance != null) // FIX: Null check to prevent crash
                AudioManager.Instance.PlaySFX(random == 1 ? SFXClips.BushSound : SFXClips.GrassSound);
            OnRemove();
        }
    }
}
