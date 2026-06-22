/********************************************************************************************************************************************************
* @file TobiiInteractionTracker.cs
*
* @Copyright (C) 2022 i-trace.org
*
* This file is part of iTrace Infrastructure http://www.i-trace.org/.
* iTrace Infrastructure is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
* iTrace Infrastructure is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU General Public License for more details.
* You should have received a copy of the GNU General Public License along with iTrace Infrastructure. If not, see <https://www.gnu.org/licenses/>.
********************************************************************************************************************************************************/

using System;
using System.Reflection;
using Tobii.Interaction;

namespace iTrace_Core
{
    class TobiiInteractionTracker : ITracker
    {
        private readonly String TRACKER_NAME = "Tobii 4C (Interaction)";
        private readonly String TRACKER_SERIAL_NUMBER = "Tobii Interaction";

        private Host TobiiHost;
        private object InteractionGazePointDataStream;

        private EyeStatusWindow eyeStatusWindow;
        private bool isEyeStatusOpen;

        public TobiiInteractionTracker()
        {
            isEyeStatusOpen = false;
        }

        public bool TrackerFound()
        {
            Host probeHost = null;

            try
            {
                probeHost = new Host();
                var gazePointDataStream = probeHost.Streams.CreateGazePointDataStream();
                DisposeGazePointDataStream(gazePointDataStream, false);

                return true;
            }
            catch (Exception e)
            {
                Console.WriteLine("Tobii 4C Interaction tracker not connected!");
                Console.WriteLine(e.ToString());

                return false;
            }
            finally
            {
                DisableHost(probeHost);
            }
        }

        public String GetTrackerName()
        {
            return TRACKER_NAME;
        }

        public String GetTrackerSerialNumber()
        {
            return TRACKER_SERIAL_NUMBER;
        }

        public bool StartTracker()
        {
            try
            {
                StopTracker();

                TobiiHost = new Host();
                var gazePointDataStream = TobiiHost.Streams.CreateGazePointDataStream();
                InteractionGazePointDataStream = gazePointDataStream;

                gazePointDataStream.GazePoint((x, y, timestamp) =>
                {
                    GazeHandler.Instance.EnqueueGaze(new TobiiInteractionGazeData(x, y, timestamp));
                });

                return true;
            }
            catch (Exception e)
            {
                Console.WriteLine("Tobii 4C Interaction tracking failed to start!");
                Console.WriteLine(e.ToString());
                StopTracker();

                return false;
            }
        }

        public void StopTracker()
        {
            DisposeGazePointDataStream(InteractionGazePointDataStream, true);
            InteractionGazePointDataStream = null;

            DisableHost(TobiiHost);
            TobiiHost = null;
        }

        public void EnterCalibration()
        {
            Console.WriteLine("Tobii 4C calibration is managed by the Tobii Eye Tracking software.");
        }

        public void LeaveCalibration() { }

        public void ShowEyeStatusWindow()
        {
            if (!isEyeStatusOpen)
            {
                eyeStatusWindow = new EyeStatusWindow();

                isEyeStatusOpen = true;

                eyeStatusWindow.Subscribe();

                eyeStatusWindow.Closing += (sender, e) =>
                {
                    eyeStatusWindow.Unsubscribe();
                    isEyeStatusOpen = false;
                };

                eyeStatusWindow.Show();
            }
        }

        private void DisposeGazePointDataStream(object gazePointDataStream, bool unsubscribe)
        {
            if (gazePointDataStream == null)
                return;

            try
            {
                if (unsubscribe)
                {
                    MethodInfo unsubscribeMethod = gazePointDataStream.GetType().GetMethod("Unsubscribe", Type.EmptyTypes);
                    if (unsubscribeMethod != null)
                        unsubscribeMethod.Invoke(gazePointDataStream, null);
                }

                IDisposable disposable = gazePointDataStream as IDisposable;
                if (disposable != null)
                    disposable.Dispose();
            }
            catch (Exception e)
            {
                Console.WriteLine("Tobii 4C Interaction stream cleanup failed!");
                Console.WriteLine(e.ToString());
            }
        }

        private void DisableHost(Host host)
        {
            if (host == null)
                return;

            try
            {
                host.DisableConnection();

                IDisposable disposable = host as IDisposable;
                if (disposable != null)
                    disposable.Dispose();
            }
            catch (Exception e)
            {
                Console.WriteLine("Tobii 4C Interaction host cleanup failed!");
                Console.WriteLine(e.ToString());
            }
        }
    }
}
