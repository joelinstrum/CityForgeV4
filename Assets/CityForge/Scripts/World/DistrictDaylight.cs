using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

namespace CityForge.World
{
    public enum RegionTimeOfDay { Afternoon, Morning, Noon, Evening, Night }

    public enum AfternoonShadowMode { Baseline, Refined, DetailedCanopy }

    public sealed partial class PrototypeRegionView
    {
        internal static readonly RegionTimeOfDay[] DaylightChoices =
        {
            RegionTimeOfDay.Morning, RegionTimeOfDay.Noon, RegionTimeOfDay.Afternoon,
            RegionTimeOfDay.Evening, RegionTimeOfDay.Night
        };

        private const float DaylightPhaseSeconds = 180f;
        private const float DaylightMenuAnchor = .10f;
        private float daylightPhaseElapsed;
        private bool clockPaused;
        private RectTransform clockFace, clockHand;
        private Button clockPauseButton;
        private Text clockTimeLabel;
        private static readonly float[] ClockHours = { 6f, 12f, 15f, 20f, 22f };
        private Transform clockRegionSun;
        private Dropdown daylightPicker;
        private Dropdown afternoonShadowPicker;
        public AfternoonShadowMode AfternoonShadows { get; private set; } = AfternoonShadowMode.Refined;
        internal bool UseRefinedAfternoon => TimeOfDay == RegionTimeOfDay.Afternoon &&
            AfternoonShadows != AfternoonShadowMode.Baseline;
        private GameObject afternoonLightingButton;
        private GameObject afternoonLightingPanel;
        private readonly float[] afternoonLighting = (float[])AfternoonDefaults.Clone();
        private static bool LinearLighting => QualitySettings.activeColorSpace == ColorSpace.Linear;
        internal static readonly float[] LinearAfternoonDefaults = { 31f, 2.7379f, 1.096f, .62f, .68f };
        internal static readonly float[] AfternoonDefaults = { 36f, 1.23f, .98f, .62f, .05f };
        private bool afternoonCalibration = true;
        internal bool AfternoonCalibrationEnabled => afternoonCalibration;
        internal bool UseAfternoonCalibration => TimeOfDay == RegionTimeOfDay.Afternoon && afternoonCalibration;
        internal float AfternoonElevation => afternoonLighting[0];
        internal float AfternoonSunlight => afternoonLighting[1];
        internal float AfternoonAmbient => afternoonLighting[2];
        internal float AfternoonShadowStrength => afternoonLighting[3];
        internal float AfternoonExposure => afternoonLighting[4];

        public RegionTimeOfDay TimeOfDay { get; private set; }

        private void BuildDaylightPicker(Transform hud, Font font)
        {
            var picker = DefaultControls.CreateDropdown(new DefaultControls.Resources());
            picker.name = "Time of Day";
            var rect = (RectTransform)picker.transform;
            rect.SetParent(hud, false);
            rect.anchorMin = rect.anchorMax = new Vector2(1, DaylightMenuAnchor);
            rect.pivot = new Vector2(1, 0);
            rect.anchoredPosition = new Vector2(-25, 72);
            rect.sizeDelta = new Vector2(205, 36);
            daylightPicker = picker.GetComponent<Dropdown>();
            daylightPicker.captionText.font = daylightPicker.itemText.font = font;
            var options = new List<string>(DaylightChoices.Length);
            foreach (var time in DaylightChoices) options.Add(time.ToString());
            daylightPicker.ClearOptions();
            daylightPicker.AddOptions(options);
            daylightPicker.onValueChanged.AddListener(index => SetTimeOfDay(DaylightChoices[index]));

            var label = HudText(rect, "Time of day label", font, 16);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(.5f, 1);
            label.rectTransform.anchoredPosition = new Vector2(0, 13);
            label.rectTransform.sizeDelta = new Vector2(205, 24);
            label.alignment = TextAnchor.MiddleCenter;
            label.text = "TIME OF DAY";
            clockFace = new GameObject("District clock", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(DistrictClockFace)).GetComponent<RectTransform>();
            clockFace.SetParent(hud, false);
            clockFace.anchorMin = clockFace.anchorMax = Vector2.one;
            clockFace.pivot = new Vector2(.5f, .5f);
            clockFace.anchoredPosition = new Vector2(-51, -46);
            clockFace.sizeDelta = new Vector2(52, 52);
            var face = clockFace.GetComponent<DistrictClockFace>();
            face.raycastTarget = true;
            var input=clockFace.gameObject.AddComponent<DistrictClockInput>();
            input.Hour=()=>CurrentClockHour;input.SetHour=SetClockHour;
            var pauseHost=new GameObject("Pause clock",typeof(RectTransform),typeof(Image),typeof(Button));
            var pauseRect=(RectTransform)pauseHost.transform;pauseRect.SetParent(hud,false);pauseRect.anchorMin=pauseRect.anchorMax=Vector2.one;pauseRect.pivot=new Vector2(.5f,.5f);pauseRect.anchoredPosition=new Vector2(-51,-90);pauseRect.sizeDelta=new Vector2(76,28);
            pauseHost.GetComponent<Image>().sprite=CityForge.UI.ZoneModalArtwork.Dark;pauseHost.GetComponent<Image>().type=Image.Type.Sliced;clockPauseButton=pauseHost.GetComponent<Button>();clockPauseButton.onClick.AddListener(ToggleClockPause);
            var caption=HudText(pauseHost.transform,"Pause caption",font,14);caption.rectTransform.anchorMin=Vector2.zero;caption.rectTransform.anchorMax=Vector2.one;caption.rectTransform.offsetMin=caption.rectTransform.offsetMax=Vector2.zero;caption.alignment=TextAnchor.MiddleCenter;caption.text="Pause";
            clockTimeLabel=HudText(hud,"Clock time",font,13);clockTimeLabel.rectTransform.anchorMin=clockTimeLabel.rectTransform.anchorMax=Vector2.one;clockTimeLabel.rectTransform.pivot=new Vector2(.5f,.5f);clockTimeLabel.rectTransform.anchoredPosition=new Vector2(-51,-117);clockTimeLabel.rectTransform.sizeDelta=new Vector2(90,22);clockTimeLabel.alignment=TextAnchor.MiddleCenter;
            var hand = new GameObject("Hour hand", typeof(RectTransform), typeof(Image));
            clockHand = (RectTransform)hand.transform;
            clockHand.SetParent(clockFace, false);
            clockHand.anchorMin = clockHand.anchorMax = new Vector2(.5f, .5f);
            clockHand.pivot = new Vector2(.5f, .13f);
            clockHand.anchoredPosition = Vector2.zero;
            clockHand.sizeDelta = new Vector2(3, 18);
            var handImage = hand.GetComponent<Image>();
            handImage.color = new Color(.93f, .80f, .55f);
            handImage.raycastTarget = false;
            var shadowPicker = DefaultControls.CreateDropdown(new DefaultControls.Resources());
            shadowPicker.name = "Afternoon Shadows";
            var shadowRect = (RectTransform)shadowPicker.transform;
            shadowRect.SetParent(hud, false);
            shadowRect.anchorMin = shadowRect.anchorMax = rect.anchorMin;
            shadowRect.pivot = rect.pivot;
            shadowRect.anchoredPosition = new Vector2(-25, 177);
            shadowRect.sizeDelta = rect.sizeDelta;
            afternoonShadowPicker = shadowPicker.GetComponent<Dropdown>();
            afternoonShadowPicker.captionText.font = afternoonShadowPicker.itemText.font = font;
            afternoonShadowPicker.ClearOptions();
            afternoonShadowPicker.AddOptions(new List<string> { "Shadows: Baseline", "Shadows: Refined", "Shadows: Detailed canopy" });
            afternoonShadowPicker.onValueChanged.AddListener(index => SetAfternoonShadows((AfternoonShadowMode)index));
            BuildAfternoonLightingPanel(hud, font);
            RefreshDaylightPicker();
        }

        private void BuildAfternoonLightingPanel(Transform hud, Font font)
        {
            Button AddButton(Transform parent, string caption, Vector2 position, Vector2 size)
            {
                var button = DefaultControls.CreateButton(new DefaultControls.Resources());
                button.name = caption;
                var rect = (RectTransform)button.transform;
                rect.SetParent(parent, false);
                rect.anchorMin = rect.anchorMax = new Vector2(1, parent == hud ? DaylightMenuAnchor : 0);
                rect.pivot = new Vector2(1, 0);
                rect.anchoredPosition = position;
                rect.sizeDelta = size;
                var label = button.GetComponentInChildren<Text>();
                label.font = font;
                label.text = caption;
                return button.GetComponent<Button>();
            }

            var defaults = LinearLighting ? LinearAfternoonDefaults : AfternoonDefaults;
            Array.Copy(defaults, afternoonLighting, defaults.Length);
            var open = AddButton(hud, "Afternoon lighting", new Vector2(-25, 219), new Vector2(205, 32));
            afternoonLightingButton = open.gameObject;
            afternoonLightingPanel = new GameObject("Afternoon lighting controls", typeof(RectTransform), typeof(Image));
            var panel = (RectTransform)afternoonLightingPanel.transform;
            panel.SetParent(hud, false);
            panel.anchorMin = panel.anchorMax = new Vector2(1, DaylightMenuAnchor);
            panel.pivot = new Vector2(1, 0);
            panel.anchoredPosition = new Vector2(-25, 257);
            panel.sizeDelta = new Vector2(300, 268);
            panel.GetComponent<Image>().color = new Color(.08f, .12f, .16f, .97f);
            panel.gameObject.SetActive(false);
            open.onClick.AddListener(() => panel.gameObject.SetActive(!panel.gameObject.activeSelf));

            var compare = AddButton(panel, "Lighting: Calibrated", new Vector2(-12, 10), new Vector2(174, 28));
            var reset = AddButton(panel, "Reset", new Vector2(-194, 10), new Vector2(94, 28));
            var names = new[] { "Sun elevation", "Sunlight", "Ambient fill", "Shadow strength", "Exposure" };
            var formats = new[] { "0°", "0.00×", "0.00×", "0%", "+0.00 EV;-0.00 EV;0.00 EV" };
            var minimum = new[] { 15f, .65f, .60f, .30f, -.75f };
            var maximum = LinearLighting
                ? new[] { 65f, 3.30f, 2.15f, .85f, 1.35f }
                : new[] { 65f, 1.65f, 1.30f, .85f, .50f };
            var sliders = new Slider[names.Length];

            void RefreshCalibration()
            {
                compare.GetComponentInChildren<Text>().text = afternoonCalibration ? "Lighting: Calibrated" : "Lighting: Previous";
                foreach (var slider in sliders) slider.interactable = afternoonCalibration;
                ApplyDistrictDaylight();
            }

            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                float bottom = 224 - i * 43;
                var label = HudText(panel, names[i], font, 15);
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(.5f, 0);
                label.rectTransform.anchoredPosition = new Vector2(0, bottom + 25);
                label.rectTransform.sizeDelta = new Vector2(274, 20);
                label.alignment = TextAnchor.MiddleLeft;
                void UpdateLabel(float value) => label.text = names[index] + "   " + value.ToString(formats[index]);
                UpdateLabel(afternoonLighting[i]);

                var sliderObject = DefaultControls.CreateSlider(new DefaultControls.Resources());
                sliderObject.name = names[i] + " slider";
                var rect = (RectTransform)sliderObject.transform;
                rect.SetParent(panel, false);
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0);
                rect.anchoredPosition = new Vector2(0, bottom + 7);
                rect.sizeDelta = new Vector2(274, 18);
                var slider = sliders[i] = sliderObject.GetComponent<Slider>();
                slider.minValue = minimum[i];
                slider.maxValue = maximum[i];
                slider.wholeNumbers = i == 0;
                slider.SetValueWithoutNotify(afternoonLighting[i]);
                slider.onValueChanged.AddListener(value =>
                {
                    afternoonLighting[index] = value;
                    UpdateLabel(value);
                    ApplyDistrictDaylight();
                });
            }

            compare.onClick.AddListener(() =>
            {
                afternoonCalibration = !afternoonCalibration;
                RefreshCalibration();
            });
            reset.onClick.AddListener(() =>
            {
                for (int i = 0; i < sliders.Length; i++) sliders[i].value = defaults[i];
                afternoonCalibration = true;
                RefreshCalibration();
            });
        }

        public void SetAfternoonShadows(AfternoonShadowMode mode)
        {
            if (!Enum.IsDefined(typeof(AfternoonShadowMode), mode))
                throw new ArgumentOutOfRangeException(nameof(mode));
            AfternoonShadows = mode;
            if (TimeOfDay == RegionTimeOfDay.Afternoon && ApprovedDistrict)
                ApprovedDistrict.ApplyDistrictSun();
            RefreshDaylightPicker();
        }

        public void SetTimeOfDay(RegionTimeOfDay time)
        {
            daylightPhaseElapsed = 0f;
            ApplyTimeOfDay(time, resetHistory: true);
        }

        internal bool ClockPaused=>clockPaused;
        internal void RestoreClock(SavedRegionInfo info)
        {
            if(!info.hasClockHour)return;clockPaused=info.clockPaused;
            float hour=info.clockHour<6?info.clockHour+24:info.clockHour;int phase=ClockHours.Length-1;
            for(int i=0;i<ClockHours.Length-1;i++)if(hour>=ClockHours[i]&&hour<ClockHours[i+1]){phase=i;break;}
            TimeOfDay=DaylightChoices[phase];float end=phase+1<ClockHours.Length?ClockHours[phase+1]:30;
            daylightPhaseElapsed=Mathf.InverseLerp(ClockHours[phase],end,hour)*DaylightPhaseSeconds;
        }
        internal float CurrentClockHour
        {
            get {int phase=Array.IndexOf(DaylightChoices,TimeOfDay);if(phase<0)return 15;
                float end=phase+1<ClockHours.Length?ClockHours[phase+1]:30;
                return Mathf.Repeat(Mathf.Lerp(ClockHours[phase],end,daylightPhaseElapsed/DaylightPhaseSeconds),24);}
        }
        private void ToggleClockPause(){clockPaused=!clockPaused;if(clockHand)clockHand.GetComponent<Image>().color=clockPaused?new Color(1,.5f,.16f):new Color(.93f,.8f,.55f);RefreshDaylightPicker();}
        internal void SetClockHour(float hour)
        {
            hour=Mathf.Repeat(hour,24);float unwrapped=hour<6?hour+24:hour;int phase=ClockHours.Length-1;
            for(int i=0;i<ClockHours.Length-1;i++)if(unwrapped>=ClockHours[i]&&unwrapped<ClockHours[i+1]){phase=i;break;}
            float end=phase+1<ClockHours.Length?ClockHours[phase+1]:30;
            daylightPhaseElapsed=Mathf.InverseLerp(ClockHours[phase],end,unwrapped)*DaylightPhaseSeconds;
            ApplyTimeOfDay(DaylightChoices[phase],resetHistory:true);
            if(ApprovedDistrict)ApprovedDistrict.InterpolateDistrictSun(TimeOfDay,DaylightChoices[(phase+1)%DaylightChoices.Length],daylightPhaseElapsed/DaylightPhaseSeconds);
            UpdateClockHand(phase,daylightPhaseElapsed/DaylightPhaseSeconds);
        }

        private void TickDistrictClock()
        {
            if(ZoningSimulationPaused)return;
            if (clockPaused || SelectedDistrict < 0 || DistrictLoading || IsSaving) return;
            int phase = Array.IndexOf(DaylightChoices, TimeOfDay);
            if (phase < 0) return;
            AdvanceDistrictClock(Time.unscaledDeltaTime);
            phase = Array.IndexOf(DaylightChoices, TimeOfDay);
            var next = DaylightChoices[(phase + 1) % DaylightChoices.Length];
            float phaseProgress = daylightPhaseElapsed / DaylightPhaseSeconds;
            UpdateClockHand(phase, phaseProgress);
            if (ApprovedDistrict)
                ApprovedDistrict.InterpolateDistrictSun(TimeOfDay, next, phaseProgress);
            else
            {
                if (!clockRegionSun) clockRegionSun = transform.Find("RegionSun");
                if (clockRegionSun)
                    clockRegionSun.rotation = BlendSunRotation(TimeOfDay, SunRotation(HeldDaylight(TimeOfDay), 32f), SunRotation(next, 32f), phaseProgress);
            }
        }

        // Consume real seconds at exact phase / 21:00 boundaries, including long frames.
        internal void AdvanceDistrictClock(float seconds)
        {
            while (seconds > .000001f)
            {
                int phase = Array.IndexOf(DaylightChoices, TimeOfDay);
                if (phase < 0) return;
                float start = ClockHours[phase];
                float end = phase + 1 < ClockHours.Length ? ClockHours[phase + 1] : 30f;
                float hour = Mathf.Lerp(start, end, daylightPhaseElapsed / DaylightPhaseSeconds);
                bool overnight = hour >= 21f;
                float rate = overnight ? 12f / 60f : (end - start) * ClockPhaseSpeed(TimeOfDay) / DaylightPhaseSeconds;
                float boundary = !overnight && end > 21f ? 21f : end;
                float available = Mathf.Max(0f, (boundary - hour) / rate);
                float step = Mathf.Min(seconds, available);
                daylightPhaseElapsed += step * rate / (end - start) * DaylightPhaseSeconds;
                seconds -= step;
                if (step + .00001f >= available)
                {
                    if (boundary == end)
                    {
                        daylightPhaseElapsed = 0f;
                        ApplyTimeOfDay(DaylightChoices[(phase + 1) % DaylightChoices.Length], resetHistory: false);
                    }
                    else daylightPhaseElapsed = (boundary - start) / (end - start) * DaylightPhaseSeconds;
                }
            }
        }

        private static float ClockPhaseSpeed(RegionTimeOfDay phase) => phase switch
        {
            RegionTimeOfDay.Morning or RegionTimeOfDay.Evening => 2f,
            RegionTimeOfDay.Night => 4f,
            _ => 1f
        };

        internal static RegionTimeOfDay HeldDaylight(RegionTimeOfDay phase) =>
            phase == RegionTimeOfDay.Afternoon ? RegionTimeOfDay.Noon : phase;

        internal static float LateAfternoonProgress(float progress) => Mathf.InverseLerp(.8f, 1f, progress);

        internal static float MorningLightingProgress(float progress) => Mathf.SmoothStep(0f, 1f, progress);

        // Warm evening begins at 20:00; the darker night begins at 22:00.
        internal const float EveningSunIntensity = .85f;
        internal static readonly Color EveningSunColor = new(1f, .84f, .66f);
        internal const float NightSunIntensity = .58f;
        internal static readonly Color NightSunColor = new(.80f, .88f, 1f);
        internal static float SunriseProgress(float hour) => hour >= 12f ? 0f
            : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(5f, 8f, hour));
        internal static float SkyNightAmount(float hour) => hour >= 12f
            ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(19f, 22f, hour))
            : 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(5f, 7.5f, hour));

        private void UpdateClockHand(int phase, float blend)
        {
            if(clockPauseButton)clockPauseButton.GetComponentInChildren<Text>().text=clockPaused?"Resume":"Pause";
            if(clockTimeLabel){int h=Mathf.RoundToInt(CurrentClockHour)%24;clockTimeLabel.text=$"{(h%12==0?12:h%12)} {(h<12?"AM":"PM")}";}
            if (!clockHand || phase < 0) return;
            float nextHour = phase + 1 < ClockHours.Length ? ClockHours[phase + 1] : ClockHours[0] + 24f;
            float hour = Mathf.Lerp(ClockHours[phase], nextHour, blend);
            clockHand.localRotation = Quaternion.Euler(0f, 0f, -hour * 30f);
            clockHand.GetComponent<Image>().color=clockPaused?new Color(1,.5f,.16f):new Color(.93f,.8f,.55f);
        }

        private void ApplyTimeOfDay(RegionTimeOfDay time, bool resetHistory)
        {
            if (!Enum.IsDefined(typeof(RegionTimeOfDay), time))
                throw new ArgumentOutOfRangeException(nameof(time));
            bool changed = TimeOfDay != time;
            TimeOfDay = time;
            if (changed)
            {
                if (lotInstances)
                    foreach (var windows in lotInstances.GetComponentsInChildren<ResidentialWindowLights>())
                        windows.SetTime(time);
                LamppostLight.ApplyTime(lotInstances, time);
                LamppostLight.ApplyTime(streetscapeRoot, time);
                RigidVehiclePresentation.ApplyTime(pedestrianRoot, time);
            }
            RefreshTrafficVisibility();
            ApplyDistrictDaylight();
            // A daylight preset is a lighting cut. Drop history from the previous sun/exposure.
            if (resetHistory && changed && SelectedDistrict >= 0 && GetComponentInChildren<CityForge.CameraSystem.CityForgeCameraController>() is { } rig &&
                rig.TryGetComponent<UniversalAdditionalCameraData>(out var cameraData) &&
                cameraData.antialiasing == AntialiasingMode.TemporalAntiAliasing)
                cameraData.resetHistory = true;
            RefreshDaylightPicker();
        }

        private void RefreshDaylightPicker()
        {
            if (!daylightPicker) return;
            daylightPicker.gameObject.SetActive(false);
            clockFace.gameObject.SetActive(SelectedDistrict >= 0);
            if(clockPauseButton)clockPauseButton.gameObject.SetActive(SelectedDistrict>=0);
            if(clockTimeLabel)clockTimeLabel.gameObject.SetActive(SelectedDistrict>=0);
            UpdateClockHand(Array.IndexOf(DaylightChoices, TimeOfDay),
                daylightPhaseElapsed / DaylightPhaseSeconds);
            if (zoneWealthPicker) zoneWealthPicker.gameObject.SetActive(false);
            daylightPicker.SetValueWithoutNotify(Array.IndexOf(DaylightChoices, TimeOfDay));
            afternoonShadowPicker.gameObject.SetActive(false);
            afternoonLightingButton.SetActive(false);
            afternoonLightingPanel.SetActive(false);
            afternoonShadowPicker.SetValueWithoutNotify((int)AfternoonShadows);
        }

        private void ApplyDistrictDaylight()
        {
            if (SelectedDistrict < 0) return;
            if (ApprovedDistrict)
            {
                ApprovedDistrict.ApplyDistrictDaylight(TimeOfDay);
                return;
            }
            var lighting = HeldDaylight(TimeOfDay);
            var sun = transform.Find("RegionSun");
            if (sun) ApplySun(sun.GetComponent<Light>(), lighting, Quaternion.Euler(32f, 205f, 0f),
                RegionSunIntensity * DistrictSunScale, new Color(1f, .94f, .82f));
            ApplyAmbient(LotDaylightProbe(), new Color(.32f, .38f, .46f), new Color(.22f, .245f, .25f),
                new Color(.105f, .095f, .08f), 1f, lighting);
        }

        // Shared noon-only sunlight adjustment; keep exposure, ambient and phase timing independent.
        internal const float NoonSunScale = .95f;
        internal const float NoonAmbientFillScale = 1.40f;
        private const float NoonElevation = 55f;
        private static readonly Color NoonSunColor = new Color(1f, .99f, .965f);

        internal static Color CalibratedAmbientTint(RegionTimeOfDay time) =>
            time == RegionTimeOfDay.Noon ? new Color(.98f, .995f, 1.015f) : new Color(.96f, .985f, 1.035f);

        internal static void ApplyCalibratedGrade(ColorAdjustments grade, RegionTimeOfDay time, float exposure, bool linear)
        {
            bool noon = time == RegionTimeOfDay.Noon;
            grade.postExposure.Override(noon ? exposure - .16f : exposure);
            grade.contrast.overrideState = linear;
            grade.contrast.value = noon ? 3f : 6f;
            grade.saturation.overrideState = linear || noon;
            grade.saturation.value = noon ? -7f : 0f;
        }

        internal static void ApplySun(Light light, RegionTimeOfDay time, Quaternion afternoonRotation,
            float afternoonIntensity, Color afternoonColor)
        {
            var (intensity, color) = time switch
            {
                RegionTimeOfDay.Morning => (.85f, new Color(1f, .84f, .66f)),
                RegionTimeOfDay.Noon => (.76f * NoonSunScale, NoonSunColor),
                RegionTimeOfDay.Evening => (EveningSunIntensity, EveningSunColor),
                RegionTimeOfDay.Night => (NightSunIntensity, NightSunColor),
                _ => (1f, afternoonColor)
            };
            light.transform.rotation = SunRotation(time, afternoonRotation.eulerAngles.x);
            light.intensity = afternoonIntensity * intensity;
            light.color = color;
        }

        internal static Quaternion BlendSunRotation(RegionTimeOfDay phase, Quaternion from, Quaternion to, float progress)
        {
            if (phase == RegionTimeOfDay.Noon) return from;
            if (phase == RegionTimeOfDay.Afternoon)
            {
                var late = Quaternion.Slerp(from, to, .52f);
                return progress < .8f
                    ? Quaternion.Slerp(from, late, Mathf.SmoothStep(0f, 1f, progress / .8f))
                    : Quaternion.Slerp(late, to, Mathf.SmoothStep(0f, 1f, LateAfternoonProgress(progress)));
            }
            if (phase != RegionTimeOfDay.Morning)
                return Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, progress));

            // Ease the sun upward through the morning while its heading follows the clock.
            var start = from.eulerAngles;
            var end = to.eulerAngles;
            float rise = MorningLightingProgress(progress);
            return Quaternion.Euler(Mathf.LerpAngle(start.x, end.x, rise),
                Mathf.LerpAngle(start.y, end.y, progress), 0f);
        }

        internal static Quaternion SunRotation(RegionTimeOfDay time, float afternoonElevation, float afternoonHeading = 65f) =>
            time switch
            {
                RegionTimeOfDay.Morning => Quaternion.Euler(12f, 270f, 0f),
                RegionTimeOfDay.Noon => Quaternion.Euler(NoonElevation, 33f, 0f),
                RegionTimeOfDay.Evening => Quaternion.Euler(16f, 90f, 0f),
                RegionTimeOfDay.Night => Quaternion.Euler(38f, 90f, 0f),
                _ => Quaternion.Euler(afternoonElevation, afternoonHeading, 0f)
            };

        internal static void ApplyCalibratedSun(Light light, RegionTimeOfDay time, float baseIntensity,
            float elevation, float sunlight, bool linear)
        {
            bool noon = time == RegionTimeOfDay.Noon;
            light.transform.rotation = noon ? Quaternion.Euler(NoonElevation, 33f, 0f)
                : SunRotation(time, elevation, linear ? 25f : 65f);
            // The higher noon sun puts more light onto roofs and terrain.
            light.intensity = baseIntensity * sunlight * (noon ? (linear ? .70f : .76f) * NoonSunScale : 1f);
            light.color = noon ? NoonSunColor : linear ? new Color(1f, .927f, .8058f) : new Color(1f, .97f, .90f);
        }

        internal static void ApplyAmbient(SphericalHarmonicsL2 probe, Color sky, Color equator, Color ground,
            float intensity, RegionTimeOfDay time, float ambientScale = 1f, Color? ambientTint = null)
        {
            var (level, tint) = AmbientPreset(time);
            tint *= ambientTint ?? Color.white;
            RenderSettings.ambientSkyColor = sky * tint;
            RenderSettings.ambientEquatorColor = equator * tint;
            RenderSettings.ambientGroundColor = ground * tint;
            const float districtFillScale = .90f;
            RenderSettings.ambientIntensity = intensity * level * districtFillScale * ambientScale;
            RenderSettings.ambientProbe = TintDistrictProbe(probe, time, ambientScale, ambientTint) * districtFillScale;
        }

        internal static SphericalHarmonicsL2 TintDistrictProbe(SphericalHarmonicsL2 probe, RegionTimeOfDay time, float ambientScale = 1f, Color? ambientTint = null)
        {
            var (level, tint) = AmbientPreset(time);
            tint *= ambientTint ?? Color.white;
            for (int channel = 0; channel < 3; channel++)
            for (int coefficient = 0; coefficient < 9; coefficient++)
                probe[channel, coefficient] *= level * tint[channel] * ambientScale;
            return probe;
        }

        internal static (float level, Color tint) AmbientPreset(RegionTimeOfDay time) => time switch
            {
                RegionTimeOfDay.Morning => (1.05f, new Color(1f, .97f, .94f)),
                RegionTimeOfDay.Evening => (1f, Color.white),
                RegionTimeOfDay.Night => (.83f, new Color(.85f, .92f, 1f)),
                _ => (1f, Color.white)
            };
    }

    internal sealed class DistrictClockFace : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            const int segments = 48;
            float radius = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * .5f;
            var rim = new Color32(165, 149, 107, 255);
            var fill = new Color32(26, 35, 43, 245);
            mesh.AddVert(Vector3.zero, fill, Vector2.zero);
            for (int i = 0; i < segments; i++)
            {
                float angle = i * 2f * Mathf.PI / segments;
                var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                mesh.AddVert(direction * (radius - 2f), fill, Vector2.zero);
                mesh.AddVert(direction * (radius - 2f), rim, Vector2.zero);
                mesh.AddVert(direction * radius, rim, Vector2.zero);
            }

            for (int i = 0; i < segments; i++)
            {
                int a = 1 + i * 3;
                int b = 1 + ((i + 1) % segments) * 3;
                mesh.AddTriangle(0, b, a);
                mesh.AddTriangle(a + 1, b + 1, a + 2);
                mesh.AddTriangle(a + 2, b + 1, b + 2);
            }
        }
    }

    public sealed partial class MeadowDistrictLandscape
    {
        private static readonly int FoliageShadowCutout = Shader.PropertyToID("_CityForgeFoliageShadowCutout");
        private float savedFoliageShadowCutout;
        private Volume afternoonCalibrationVolume;
        private ColorAdjustments afternoonColor;
        private float seasonalShadowStrength;
        internal bool CalibratedAfternoon => !IsRegionOverview && View.UseAfternoonCalibration;
        internal bool LinearAfternoon => (CalibratedAfternoon || UseBalancedNoon(View.TimeOfDay)) && QualitySettings.activeColorSpace == ColorSpace.Linear;
        internal static readonly Vector3 AfternoonSkyDirection = new Vector3(.70f, .12f, -.70f).normalized;
        internal SphericalHarmonicsL2 AddAfternoonSkyFill(SphericalHarmonicsL2 probe)
        {
            if (LinearAfternoon)
                probe.AddDirectionalLight(AfternoonSkyDirection, new Color(.80f, .89f, 1f), .49f * DistrictAmbientScale / 1.096f);
            return probe;
        }

        internal float DistrictAmbientScale =>
            ((CalibratedAfternoon || UseBalancedNoon(View.TimeOfDay)) ? View.AfternoonAmbient : 1f) *
            (View.TimeOfDay == RegionTimeOfDay.Noon && !IsRegionOverview ? PrototypeRegionView.NoonAmbientFillScale : 1f);
        internal Color DistrictAmbientTint => CalibratedAfternoon || UseBalancedNoon(View.TimeOfDay)
            ? PrototypeRegionView.CalibratedAmbientTint(PrototypeRegionView.HeldDaylight(View.TimeOfDay)) : Color.white;

        private void BuildAfternoonCalibrationVolume()
        {
            if (IsRegionOverview) return;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var tone = profile.Add<Tonemapping>(false);
            tone.mode.Override(TonemappingMode.ACES);
            afternoonColor = profile.Add<ColorAdjustments>(false);
            owned.Add(profile);
            owned.Add(tone);
            owned.Add(afternoonColor);
            afternoonCalibrationVolume = new GameObject("Afternoon calibration volume").AddComponent<Volume>();
            afternoonCalibrationVolume.transform.SetParent(transform, false);
            afternoonCalibrationVolume.isGlobal = true;
            afternoonCalibrationVolume.priority = 31;
            afternoonCalibrationVolume.sharedProfile = profile;
            ApplyAfternoonExposure();
        }

        private void ApplyAfternoonExposure()
        {
            if (!afternoonCalibrationVolume) return;
            afternoonCalibrationVolume.weight = 1f;
            afternoonCalibrationVolume.enabled = CalibratedAfternoon || UseBalancedNoon(View.TimeOfDay);
            PrototypeRegionView.ApplyCalibratedGrade(afternoonColor, PrototypeRegionView.HeldDaylight(View.TimeOfDay), View.AfternoonExposure, LinearAfternoon);
        }

        private readonly List<(Light light, Quaternion rotation, float intensity, Color color, bool pipelineBias, float depthBias, float normalBias)> districtSuns = new();

        private bool UseBalancedNoon(RegionTimeOfDay time) =>
            PrototypeRegionView.HeldDaylight(time) == RegionTimeOfDay.Noon && !IsRegionOverview;

        internal void InterpolateDistrictSun(RegionTimeOfDay current, RegionTimeOfDay next, float progress)
        {
            bool morning = current == RegionTimeOfDay.Morning && next == RegionTimeOfDay.Noon;
            float morningBlend = morning ? PrototypeRegionView.MorningLightingProgress(progress) : 0f;
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            if (morning && afternoonCalibrationVolume)
            {
                afternoonCalibrationVolume.enabled = true;
                afternoonCalibrationVolume.weight = morningBlend;
                PrototypeRegionView.ApplyCalibratedGrade(afternoonColor, next, View.AfternoonExposure, linear);
            }
            if (current == RegionTimeOfDay.Afternoon && afternoonCalibrationVolume)
                afternoonCalibrationVolume.weight = 1f - Mathf.SmoothStep(0f, 1f, PrototypeRegionView.LateAfternoonProgress(progress));
            float hour = View.CurrentClockHour;
            bool dawn = current is RegionTimeOfDay.Night or RegionTimeOfDay.Morning;
            if (dawn) ApplyDawnAmbient(hour);
            foreach (var sun in districtSuns)
            {
                var from = Rotation(PrototypeRegionView.HeldDaylight(current), sun.rotation.eulerAngles.x);
                var to = Rotation(next, sun.rotation.eulerAngles.x);
                sun.light.transform.rotation = PrototypeRegionView.BlendSunRotation(current, from, to, progress);
                if (morning)
                {
                    float noonIntensity = View.AfternoonSunlight * (linear ? .70f : .76f) * PrototypeRegionView.NoonSunScale;
                    sun.light.intensity = sun.intensity * Mathf.Lerp(Mathf.Lerp(PrototypeRegionView.NightSunIntensity, .85f, PrototypeRegionView.SunriseProgress(hour)), noonIntensity, morningBlend);
                    sun.light.color = Color.Lerp(Color.Lerp(PrototypeRegionView.NightSunColor, new Color(1f, .84f, .66f), PrototypeRegionView.SunriseProgress(hour)),
                        new Color(1f, .99f, .965f), morningBlend);
                }
                else if (current == RegionTimeOfDay.Night)
                {
                    float rise = PrototypeRegionView.SunriseProgress(hour);
                    sun.light.intensity = sun.intensity * Mathf.Lerp(PrototypeRegionView.NightSunIntensity, .85f, rise);
                    sun.light.color = Color.Lerp(PrototypeRegionView.NightSunColor, new Color(1f, .84f, .66f), rise);
                }
                else if (current is RegionTimeOfDay.Afternoon or RegionTimeOfDay.Evening)
                {
                    bool afternoon = current == RegionTimeOfDay.Afternoon;
                    float fromIntensity = afternoon ? View.AfternoonSunlight * (linear ? .70f : .76f) : PrototypeRegionView.EveningSunIntensity;
                    var fromColor = afternoon ? new Color(1f, .99f, .965f) : PrototypeRegionView.EveningSunColor;
                    float blend = Mathf.SmoothStep(0f, 1f, afternoon ? PrototypeRegionView.LateAfternoonProgress(progress) : progress);
                    sun.light.intensity = sun.intensity * Mathf.Lerp(fromIntensity, afternoon ? PrototypeRegionView.EveningSunIntensity : PrototypeRegionView.NightSunIntensity, blend);
                    sun.light.color = Color.Lerp(fromColor,
                        afternoon ? PrototypeRegionView.EveningSunColor : PrototypeRegionView.NightSunColor, blend);
                }
            }

            ApplyProductionAfternoonLighting(current, progress);

            Quaternion Rotation(RegionTimeOfDay phase, float baselineElevation)
            {
                bool calibrated = phase == RegionTimeOfDay.Afternoon && View.AfternoonCalibrationEnabled;
                return PrototypeRegionView.SunRotation(phase,
                    calibrated ? View.AfternoonElevation : baselineElevation,
                    calibrated && QualitySettings.activeColorSpace == ColorSpace.Linear ? 25f : 65f);
            }
        }

        private void ApplyDawnAmbient(float hour)
        {
            if (!settingsApplied) return;
            float rise = PrototypeRegionView.SunriseProgress(hour);
            var night = PrototypeRegionView.AmbientPreset(RegionTimeOfDay.Night);
            var morning = PrototypeRegionView.AmbientPreset(RegionTimeOfDay.Morning);
            float noon = hour >= 6f && hour < 12f ? PrototypeRegionView.MorningLightingProgress(Mathf.InverseLerp(6f, 12f, hour)) : 0f;
            float level = Mathf.Lerp(Mathf.Lerp(night.level, morning.level, rise), 1f, noon);
            float noonFill = Mathf.Lerp(1f, PrototypeRegionView.NoonAmbientFillScale, noon);
            var tint = Color.Lerp(Color.Lerp(night.tint, morning.tint, rise), Color.white, noon) * DistrictAmbientTint;
            RenderSettings.ambientSkyColor = Baseline.ambientSky * tint;
            RenderSettings.ambientEquatorColor = Baseline.ambientEquator * tint;
            RenderSettings.ambientGroundColor = Baseline.ambientGround * tint;
            RenderSettings.ambientIntensity = Baseline.ambientIntensity * 1.20f * level * .90f * DistrictAmbientScale * noonFill;
            var probe = new SphericalHarmonicsL2();
            for (int c = 0; c < 3; c++)
            for (int k = 0; k < 9; k++)
                probe[c, k] = Baseline.ambientSH[c * 9 + k] * (c == 2 ? 1.28f : 1.20f) * level * tint[c] * .90f * DistrictAmbientScale * noonFill;
            RenderSettings.ambientProbe = probe;
        }

        internal void ApplyDistrictSun()
        {
            var time = PrototypeRegionView.HeldDaylight(View.TimeOfDay);
            bool refined = !IsRegionOverview && time == RegionTimeOfDay.Afternoon && View.UseRefinedAfternoon;
            bool balanced = UseBalancedNoon(time);
            if (settingsApplied && !IsRegionOverview)
                Shader.SetGlobalFloat(FoliageShadowCutout,
                    refined && View.AfternoonShadows == AfternoonShadowMode.DetailedCanopy ? .16f : 0f);
            foreach (var sun in districtSuns)
            {
                PrototypeRegionView.ApplySun(sun.light, time, sun.rotation, sun.intensity, sun.color);
                var lightData = sun.light.GetUniversalAdditionalLightData();
                lightData.usePipelineSettings = !refined && sun.pipelineBias;
                lightData.softShadowQuality = SoftShadowQuality.Low;
                // URP scales caster bias by the soft filter radius. Keep thin rail shadows close to the ground.
                sun.light.shadowBias = refined ? .04f : sun.depthBias;
                sun.light.shadowNormalBias = refined ? .14f : sun.normalBias;
                sun.light.shadows = refined || balanced ? LightShadows.Soft : LightShadows.Hard;
                if (refined)
                    sun.light.color = new Color(sun.color.r, sun.color.g * .985f, sun.color.b * .955f);
                sun.light.shadowStrength = CalibratedAfternoon || balanced ? View.AfternoonShadowStrength : seasonalShadowStrength;
                if (CalibratedAfternoon || balanced)
                    PrototypeRegionView.ApplyCalibratedSun(sun.light, time, sun.intensity,
                        View.AfternoonElevation, View.AfternoonSunlight, LinearAfternoon);
            }
        }

        internal void ApplyDistrictDaylight(RegionTimeOfDay time)
        {
            ApplyDistrictSun();
            ApplyAfternoonExposure();
            if (!settingsApplied) return;
            var irradiance = new SphericalHarmonicsL2();
            for (int channel = 0; channel < 3; channel++)
            for (int coefficient = 0; coefficient < 9; coefficient++)
                irradiance[channel, coefficient] = Baseline.ambientSH[channel * 9 + coefficient] * (channel == 2 ? 1.28f : 1.20f);
            PrototypeRegionView.ApplyAmbient(irradiance, Baseline.ambientSky, Baseline.ambientEquator,
                Baseline.ambientGround, Baseline.ambientIntensity * 1.20f, PrototypeRegionView.HeldDaylight(time), DistrictAmbientScale, DistrictAmbientTint);
            if (LinearAfternoon)
                RenderSettings.ambientProbe = AddAfternoonSkyFill(RenderSettings.ambientProbe);
            productionAmbientFallback = RenderSettings.ambientProbe;
            ApplyProductionAfternoonLighting(time, 0f);
        }
    }
}
