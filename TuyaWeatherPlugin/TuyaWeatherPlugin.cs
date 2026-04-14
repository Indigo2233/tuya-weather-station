using NINA.Plugin;
using NINA.Plugin.Interfaces;
using NINA.Profile.Interfaces;
using System;
using System.ComponentModel;
using System.ComponentModel.Composition;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace TuyaWeatherPlugin {

    [Export(typeof(IPluginManifest))]
    public class TuyaWeatherPlugin : PluginBase, INotifyPropertyChanged {
        private readonly IPluginOptionsAccessor pluginSettings;

        [ImportingConstructor]
        public TuyaWeatherPlugin(IProfileService profileService) {
            this.pluginSettings = new NINA.Profile.PluginOptionsAccessor(profileService, Guid.Parse(this.Identifier));
        }

        public string ServerAddress {
            get => pluginSettings.GetValueString(nameof(ServerAddress), "192.168.31.19");
            set { pluginSettings.SetValueString(nameof(ServerAddress), value); RaisePropertyChanged(); }
        }

        public int ServerPort {
            get => pluginSettings.GetValueInt32(nameof(ServerPort), 11111);
            set { pluginSettings.SetValueInt32(nameof(ServerPort), value); RaisePropertyChanged(); }
        }

        public int DeviceNumber {
            get => pluginSettings.GetValueInt32(nameof(DeviceNumber), 0);
            set { pluginSettings.SetValueInt32(nameof(DeviceNumber), value); RaisePropertyChanged(); }
        }

        public override Task Teardown() {
            return base.Teardown();
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void RaisePropertyChanged([CallerMemberName] string propertyName = null) {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
