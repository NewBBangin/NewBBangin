using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Hyunwoo.Sound
{
    // SkillTreeSounds가 노드마다 붙임. 클릭하면 SkillNodeUI가 구매를 시도하고(TryBuy), 그 결과를 이 프레임 끝(LateUpdate)에 보고 소리를 냄
    //  마우스를 올릴 때 지금 상태(샀는지, 잠긴 자식 노드)를 기억해 두고 → 클릭 뒤와 비교
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SkillNodeUI))]
    public class SkillNodeSound : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        private const float EquipDelay = 0.15f;
        private const float UnlockDelay = 0.3f; // 자식 노드가 튀어나오는 연출(SkillNodeUI.popDelay)에 맞춤

        private SkillNodeUI _node;
        private bool _wasBought;
        private readonly List<string> _lockedChildren = new();
        private bool _clicked;

        private void Awake()
        {
            _node = GetComponent<SkillNodeUI>();
        }

        private void Start()
        {
            Snapshot();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            Snapshot();
            GameAudio audio = GameAudio.Instance;
            if (audio != null && audio.Bank != null) audio.PlayUi(audio.Bank.buttonHover, 0.7f);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || eventData.dragging) return;
            _clicked = true;
        }

        private void LateUpdate()
        {
            if (!_clicked) return;
            _clicked = false;

            GameAudio audio = GameAudio.Instance;
            NodeManager manager = NodeManager.Instance;
            if (audio == null || audio.Bank == null || manager == null || string.IsNullOrEmpty(_node.NodeId)) return;

            SoundBank bank = audio.Bank;
            string id = _node.NodeId;
            bool bought = manager.IsBought(id);

            audio.PlayUi(bank.nodeClick);

            if (bought && !_wasBought)
            {
                audio.PlayUi(bank.buySuccess);

                if (manager.Nodes.TryGetValue(id, out NodeData data) && data.method == UpgradeMethod.Unlock)
                    audio.PlayDelayed(bank.skillEquip, EquipDelay, 1f, 1f, SoundChannel.Ui);

                foreach (string child in _lockedChildren)
                {
                    if (!manager.IsUnlock(child)) continue;
                    audio.PlayDelayed(bank.nodeUnlock, UnlockDelay, 1f, 1f, SoundChannel.Ui);
                    break;
                }
            }
            else if (!bought)
            {
                audio.PlayUi(bank.buyFail);
            }

            Snapshot();
        }

        private void Snapshot()
        {
            NodeManager manager = NodeManager.Instance;
            _lockedChildren.Clear();
            if (manager == null || _node == null || string.IsNullOrEmpty(_node.NodeId)) return;

            _wasBought = manager.IsBought(_node.NodeId);
            if (!manager.Nodes.TryGetValue(_node.NodeId, out NodeData data)) return;

            foreach (string child in data.children)
                if (!manager.IsUnlock(child)) _lockedChildren.Add(child);
        }
    }
}
