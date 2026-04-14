using NINA.Equipment.Interfaces;
using NINA.Equipment.Interfaces.ViewModel;
using NINA.Profile.Interfaces;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;

namespace TuyaWeatherPlugin {

    [Export(typeof(IEquipmentProvider))]
    public class TuyaWeatherProvider : IEquipmentProvider<IWeatherData> {
        private readonly IProfileService profileService;

        [ImportingConstructor]
        public TuyaWeatherProvider(IProfileService profileService) {
            this.profileService = profileService;
        }

        public string Name => "Tuya Weather";

        public IList<IWeatherData> GetEquipment() {
            var devices = new List<IWeatherData>();
            try {
                var pluginSettings = new NINA.Profile.PluginOptionsAccessor(
                    profileService, Guid.Parse("A1B2C3D4-E5F6-7890-ABCD-EF1234567890"));

                string address = pluginSettings.GetValueString("ServerAddress", "192.168.31.19");
                int port = pluginSettings.GetValueInt32("ServerPort", 11111);
                int deviceNumber = pluginSettings.GetValueInt32("DeviceNumber", 0);

                devices.Add(new TuyaWeatherDriver(
                    "TuyaWeather-" + address,
                    address,
                    port,
                    deviceNumber
                ));
            } catch (Exception) {
                devices.Add(new TuyaWeatherDriver(
                    "TuyaWeather-default",
                    "192.168.31.19",
                    11111,
                    0
                ));
            }
            return devices;
        }
    }
}
