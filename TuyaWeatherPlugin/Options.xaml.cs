using System.ComponentModel.Composition;
using System.Windows;

namespace TuyaWeatherPlugin {

    [Export(typeof(ResourceDictionary))]
    partial class Options : ResourceDictionary {

        public Options() {
            InitializeComponent();
        }
    }
}
