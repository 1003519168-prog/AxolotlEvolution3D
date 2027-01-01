using System;
using Android.App;
using Android.Content.PM;
using Android.Graphics;
using Android.OS;
using Android.Views;
using Android.Widget;
using Microsoft.Xna.Framework;

namespace AxolotlEvolution3D
{
    [Activity(
        Label = "Axolotl Evolution 3D",
        MainLauncher = true,
        Exported = true,
        AlwaysRetainTaskState = true,
        LaunchMode = LaunchMode.SingleInstance,
        ScreenOrientation = ScreenOrientation.SensorLandscape,
        ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.ScreenSize | ConfigChanges.UiMode
    )]
    public class Activity1 : AndroidGameActivity
    {
        private Game1 _game;
        private View _view;

        protected override void OnCreate(Bundle bundle)
        {
            base.OnCreate(bundle);

            // Catch any unhandled exceptions and show them on screen instead of closing
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                ShowError(e.ExceptionObject?.ToString() ?? "Unknown unhandled exception");
            };

            Android.Runtime.AndroidEnvironment.UnhandledExceptionRaiser += (s, e) =>
            {
                ShowError(e.Exception?.ToString() ?? "Unknown Android exception");
                e.Handled = true;
            };

            try
            {
                _game = new Game1();
                _view = _game.Services.GetService(typeof(View)) as View;

                if (_view == null)
                {
                    ShowError("MonoGame returned a null View. Check GraphicsDevice initialization.");
                    return;
                }

                SetContentView(_view);
                _game.Run();
            }
            catch (Exception ex)
            {
                ShowError(ex.ToString());
            }
        }

        private void ShowError(string message)
        {
            RunOnUiThread(() =>
            {
                var scroll = new ScrollView(this);
                var tv = new TextView(this)
                {
                    Text = "CRASH REPORT:\n\n" + message,
                    TextSize = 12f
                };
                tv.SetTextColor(Android.Graphics.Color.White);
                tv.SetBackgroundColor(Android.Graphics.Color.DarkRed);
                tv.SetPadding(32, 32, 32, 32);
                scroll.AddView(tv);
                SetContentView(scroll);
            });
        }
    }
}
