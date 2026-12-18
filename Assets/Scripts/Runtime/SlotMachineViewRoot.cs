using SlotMachine.Core;
using UnityEngine;

namespace SlotMachine.Runtime
{
    /// <summary>
    /// Root scene reference binder connecting the MainGame scene hierarchy to
    /// <see cref="SlotMachineConfig"/> and all runtime view components.
    /// </summary>
    public sealed class SlotMachineViewRoot : MonoBehaviour
    {
        [SerializeField] private SlotMachineConfig _config;
        [SerializeField] private ReelView[] _reels;
        [SerializeField] private LeverView _leverView;
        [SerializeField] private SlotHudView _hudView;
        [SerializeField] private PopupDialogView _popupDialogView;
        [SerializeField] private RetroSoundBank _soundBank;

        public SlotMachineConfig Config => _config;
        public ReelView[] Reels => _reels;
        public LeverView LeverView => _leverView;
        public SlotHudView HudView => _hudView;
        public PopupDialogView PopupDialogView => _popupDialogView;
        public RetroSoundBank SoundBank => _soundBank;

        public void ConfigureReferences(
            SlotMachineConfig config,
            ReelView[] reels,
            LeverView leverView,
            SlotHudView hudView,
            PopupDialogView popupDialogView,
            RetroSoundBank soundBank = null)
        {
            _config = config;
            _reels = reels;
            _leverView = leverView;
            _hudView = hudView;
            _popupDialogView = popupDialogView;
            _soundBank = soundBank;
        }
    }
}
