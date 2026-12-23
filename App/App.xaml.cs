using System;
using System.Windows;
using System.Threading;

namespace SOAworker
{
    public partial class App : Application
    {
        Mutex instance;
        protected override void OnStartup(StartupEventArgs e)
        {
            instance = new Mutex(true, @"Local\SOAworker.Single"+(Array.IndexOf(e.Args,"--smoke")>=0?".Smoke":""), out bool first);
            if (!first) { MessageBox.Show("SOAworker is already open."); Shutdown(); return; }
            base.OnStartup(e);
        }
    }
}
