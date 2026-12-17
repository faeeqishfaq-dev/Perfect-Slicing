using System.Collections;
using UnityEngine;

namespace FoodSlicer
{
    public class LevelCompletePresentation : MonoBehaviour
    {
        public static LevelCompletePresentation Instance { get; private set; }

        [Header("Completion Animation Rig")]
        [SerializeField] private GameObject completionRig;
        [SerializeField] private GameObject pillow;
        [SerializeField] private Transform knifeRestPoint;
        [SerializeField] private Transform firstFlipApex;
        [SerializeField] private Transform secondFlipApex;

        [Header("Celebration VFX")]
        [SerializeField] private ParticleSystem confettiLeft;
        [SerializeField] private ParticleSystem confettiRight;
        [SerializeField] private ParticleSystem celebrationVFX;

        [Header("Level Complete UI")]
        [SerializeField] private GameObject levelCompletePanel;
        [SerializeField] private CanvasGroup levelCompletePanelCanvasGroup;
        [SerializeField] private RectTransform levelCompletePanelRect;

        [Header("Animation Space")]
        [Tooltip("Camera used to calculate screen-facing rotation and screen-space movement.")]
        [SerializeField] private Camera presentationCamera;

        [Tooltip("Local knife axis running from handle toward blade tip. " +
                 "For the current knife this is expected to be local Left (-X).")]
        [SerializeField] private Vector3 knifeLocalBladeAxis = Vector3.left;

        [Tooltip("Use unscaled time so completion animation still works if Time.timeScale is zero or slowed.")]
        [SerializeField] private bool useUnscaledTime = true;

        [Header("Pillow Introduction")]
        [SerializeField] private float pillowAppearDuration = 0.20f;

        [Header("Initial Rest")]
        [SerializeField] private float initialRestDuration = 0.25f;

        [Header("First Flip — Large Screen-Plane Somersault")]
        [Tooltip("Duration of first large flip.")]
        [SerializeField] private float firstFlipDuration = 0.42f;

        [Tooltip("Fallback height used when FirstFlipApex is not assigned.")]
        [SerializeField] private float firstFlipHeight = 0.54f;

        [Tooltip("Fallback screen-right offset used when FirstFlipApex is not assigned.")]
        [SerializeField] private float firstFlipHorizontalOffset = 0.06f;

        [Tooltip("One complete rotation. Keep this at 360.")]
        [SerializeField] private float firstFlipSpinDegrees = 360f;

        [Tooltip("Clockwise rotation when viewed by the presentation camera.")]
        [SerializeField] private bool firstFlipClockwise = true;

        [SerializeField]
        private AnimationCurve firstFlipPositionCurve =
            AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [SerializeField]
        private AnimationCurve firstFlipRotationCurve =
            AnimationCurve.Linear(0f, 0f, 1f, 1f);

        [Header("Rest After First Flip")]
        [SerializeField] private float firstLandingDuration = 0.08f;
        [SerializeField] private float firstRestDuration = 0.18f;

        [Header("Second Flip — Smaller Longitudinal Barrel Roll")]
        [SerializeField] private float secondFlipDuration = 0.38f;

        [Tooltip("Fallback height used when SecondFlipApex is not assigned.")]
        [SerializeField] private float secondFlipHeight = 0.36f;

        [Tooltip("Fallback screen-right offset used when SecondFlipApex is not assigned.")]
        [SerializeField] private float secondFlipHorizontalOffset = 0.04f;

        [Tooltip("Longitudinal roll around handle-to-blade axis. " +
                 "720 gives two complete barrel rolls.")]
        [SerializeField] private float secondFlipRollDegrees = 720f;

        [SerializeField] private bool secondFlipClockwise = true;

        [SerializeField]
        private AnimationCurve secondFlipPositionCurve =
            AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [SerializeField]
        private AnimationCurve secondFlipRotationCurve =
            AnimationCurve.Linear(0f, 0f, 1f, 1f);

        [Header("Final Landing")]
        [SerializeField] private float finalSettleDuration = 0.08f;

        [Header("Celebration Timing")]
        [SerializeField] private float confettiStartDelay = 0f;
        [SerializeField] private float confettiDuration = 0.70f;

        [Header("Level Complete Panel Timing")]
        [SerializeField] private float levelCompletePanelDelay = 0.15f;
        [SerializeField] private float levelCompletePanelFadeDuration = 0.35f;
        [SerializeField] private float levelCompletePanelScaleDuration = 0.35f;

        [Header("Scale Configuration")]
        [SerializeField]
        private Vector3 completionKnifeScale =
            new Vector3(0.32f, 0.32f, 0.32f);

        [SerializeField] private Vector3 gameplayKnifeScale = Vector3.one;
        [SerializeField] private float knifeCompletionScaleMultiplier = 1f;

        [SerializeField]
        private Vector3 pillowScale =
            new Vector3(1.35f, 1.15f, 1.35f);

        [SerializeField] private float pillowWidthScale = 1f;
        [SerializeField] private float pillowHeightScale = 1f;
        [SerializeField] private float pillowDepthScale = 1f;

        private KnifeController presentationKnife;

        // Original gameplay knife state.
        private Transform originalKnifeParent;
        private Vector3 originalKnifeLocalPosition;
        private Quaternion originalKnifeLocalRotation;
        private Vector3 originalKnifeLocalScale;
        private bool originalKnifeControllerEnabled;
        private bool knifeStateCaptured;

        private Vector3 levelCompletePanelBaseScale = Vector3.one;
        private bool panelScaleCaptured;

        public GameObject Pillow => pillow;
        public Transform KnifeRestPoint => knifeRestPoint;
        public Transform FirstFlipApex => firstFlipApex;
        public Transform SecondFlipApex => secondFlipApex;

        public float LevelCompletePanelFadeDuration =>
            levelCompletePanelFadeDuration;

        public float LevelCompletePanelScaleDuration =>
            levelCompletePanelScaleDuration;

        public Vector3 EffectivePillowScale
        {
            get
            {
                return new Vector3(
                    pillowScale.x * pillowWidthScale,
                    pillowScale.y * pillowHeightScale,
                    pillowScale.z * pillowDepthScale
                );
            }
        }

        public Vector3 EffectiveCompletionKnifeScale =>
            completionKnifeScale * knifeCompletionScaleMultiplier;

        private float FrameDeltaTime =>
            useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;

            if (presentationCamera == null)
            {
                presentationCamera = Camera.main;
            }

            ResolvePanelReferences();

            if (pillow != null)
            {
                pillow.transform.localScale = EffectivePillowScale;
                pillow.SetActive(false);
            }

            SetCompletionRigActive(false);
            HideLevelCompletePanelImmediate();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void ResolvePanelReferences()
        {
            if (levelCompletePanel == null)
            {
                return;
            }

            if (levelCompletePanelRect == null)
            {
                levelCompletePanelRect =
                    levelCompletePanel.GetComponent<RectTransform>();
            }

            if (levelCompletePanelCanvasGroup == null)
            {
                levelCompletePanelCanvasGroup =
                    levelCompletePanel.GetComponent<CanvasGroup>();

                if (levelCompletePanelCanvasGroup == null)
                {
                    levelCompletePanelCanvasGroup =
                        levelCompletePanel.AddComponent<CanvasGroup>();
                }
            }

            if (!panelScaleCaptured)
            {
                levelCompletePanelBaseScale =
                    levelCompletePanelRect != null
                        ? levelCompletePanelRect.localScale
                        : levelCompletePanel.transform.localScale;

                panelScaleCaptured = true;
            }
        }

        private void SetCompletionRigActive(bool active)
        {
            // Do not deactivate this GameObject if the script itself is on it.
            if (completionRig != null && completionRig != gameObject)
            {
                completionRig.SetActive(active);
            }
        }

        public void ResetPresentation()
        {
            RestoreKnifeGameplayState();

            if (pillow != null)
            {
                pillow.transform.localScale = EffectivePillowScale;
                pillow.SetActive(false);
            }

            StopParticle(confettiLeft);
            StopParticle(confettiRight);
            StopParticle(celebrationVFX);

            HideLevelCompletePanelImmediate();
            SetCompletionRigActive(false);

            presentationKnife = null;
        }

        private static void StopParticle(ParticleSystem particle)
        {
            if (particle != null)
            {
                particle.Stop(
                    true,
                    ParticleSystemStopBehavior.StopEmittingAndClear
                );
            }
        }

        private void CaptureKnifeGameplayState(KnifeController knife)
        {
            if (knife == null)
            {
                return;
            }

            presentationKnife = knife;

            originalKnifeParent = knife.transform.parent;
            originalKnifeLocalPosition = knife.transform.localPosition;
            originalKnifeLocalRotation = knife.transform.localRotation;
            originalKnifeLocalScale = knife.transform.localScale;
            originalKnifeControllerEnabled = knife.enabled;

            knifeStateCaptured = true;

            // Prevent normal KnifeController Update from fighting
            // against the completion presentation.
            knife.enabled = false;
        }

        private void RestoreKnifeGameplayState()
        {
            if (!knifeStateCaptured || presentationKnife == null)
            {
                knifeStateCaptured = false;
                return;
            }

            presentationKnife.transform.SetParent(
                originalKnifeParent,
                false
            );

            presentationKnife.transform.localPosition =
                originalKnifeLocalPosition;

            presentationKnife.transform.localRotation =
                originalKnifeLocalRotation;

            presentationKnife.transform.localScale =
                originalKnifeLocalScale;

            presentationKnife.enabled =
                originalKnifeControllerEnabled;

            knifeStateCaptured = false;
        }

        public IEnumerator PlayCompletionRoutine(KnifeController knife)
        {
            ResetPresentation();

            if (knife == null)
            {
                Debug.LogError(
                    "LevelCompletePresentation: KnifeController is missing.",
                    this
                );
                yield break;
            }

            SetCompletionRigActive(true);
            CaptureKnifeGameplayState(knife);

            if (presentationCamera == null)
            {
                presentationCamera = Camera.main;
            }

            Vector3 restPosition =
                knifeRestPoint != null
                    ? knifeRestPoint.position
                    : new Vector3(0f, 0.10f, 0.65f);

            Quaternion restRotation =
                knifeRestPoint != null
                    ? knifeRestPoint.rotation
                    : Quaternion.Euler(14f, 42f, -18f);

            Vector3 targetPillowScale = EffectivePillowScale;
            Vector3 targetKnifeScale = EffectiveCompletionKnifeScale;

            yield return PlayPillowIntroRoutine(
                knife,
                restPosition,
                restRotation,
                targetPillowScale,
                targetKnifeScale
            );

            SnapKnifeToRestPose(
                knife,
                restPosition,
                restRotation,
                targetKnifeScale
            );

            yield return PlayPostPillowSequenceRoutine(
                knife,
                restPosition,
                restRotation,
                targetPillowScale,
                targetKnifeScale
            );
        }

        private IEnumerator PlayPillowIntroRoutine(
            KnifeController knife,
            Vector3 restPosition,
            Quaternion restRotation,
            Vector3 targetPillowScale,
            Vector3 targetKnifeScale)
        {
            if (pillow != null)
            {
                pillow.SetActive(true);
                pillow.transform.localScale = Vector3.zero;
            }

            Vector3 knifeStartPosition =
                knife != null
                    ? knife.transform.position
                    : restPosition;

            Quaternion knifeStartRotation =
                knife != null
                    ? knife.transform.rotation
                    : restRotation;

            Vector3 knifeStartScale =
                knife != null
                    ? knife.transform.localScale
                    : gameplayKnifeScale;

            float duration = Mathf.Max(0.05f, pillowAppearDuration);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += FrameDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float smoothT = Mathf.SmoothStep(0f, 1f, t);

                if (pillow != null)
                {
                    float pillowFactor;

                    if (t < 0.75f)
                    {
                        pillowFactor = Mathf.Lerp(
                            0f,
                            1.08f,
                            t / 0.75f
                        );
                    }
                    else
                    {
                        pillowFactor = Mathf.Lerp(
                            1.08f,
                            1f,
                            (t - 0.75f) / 0.25f
                        );
                    }

                    pillow.transform.localScale =
                        targetPillowScale * pillowFactor;
                }

                if (knife != null)
                {
                    float arcHeight =
                        Mathf.Sin(t * Mathf.PI) * 0.12f;

                    Vector3 position = Vector3.Lerp(
                        knifeStartPosition,
                        restPosition,
                        smoothT
                    );

                    Vector3 screenUp =
                        presentationCamera != null
                            ? presentationCamera.transform.up
                            : Vector3.up;

                    position += screenUp * arcHeight;

                    knife.transform.position = position;

                    knife.transform.rotation = Quaternion.Slerp(
                        knifeStartRotation,
                        restRotation,
                        smoothT
                    );

                    knife.transform.localScale = Vector3.Lerp(
                        knifeStartScale,
                        targetKnifeScale,
                        smoothT
                    );
                }

                yield return null;
            }

            if (pillow != null)
            {
                pillow.transform.localScale = targetPillowScale;
            }

            SnapKnifeToRestPose(
                knife,
                restPosition,
                restRotation,
                targetKnifeScale
            );
        }

        public IEnumerator PlayPostPillowSequenceRoutine(
            KnifeController knife,
            Vector3 restPosition,
            Quaternion restRotation,
            Vector3 targetPillowScale,
            Vector3 targetKnifeScale)
        {
            Vector3 cameraForward =
                presentationCamera != null
                    ? presentationCamera.transform.forward.normalized
                    : Vector3.forward;

            Vector3 localBladeAxis =
                knifeLocalBladeAxis.sqrMagnitude > 0.0001f
                    ? knifeLocalBladeAxis.normalized
                    : Vector3.left;

            // World-space axis running along the knife from handle to blade.
            Vector3 knifeLongitudinalAxis =
                (restRotation * localBladeAxis).normalized;

            // -------------------------------------------------
            // Initial Rest
            // -------------------------------------------------

            SnapKnifeToRestPose(
                knife,
                restPosition,
                restRotation,
                targetKnifeScale
            );

            yield return WaitForDuration(initialRestDuration);

            // -------------------------------------------------
            // First Flip: Screen-plane 360-degree somersault
            // -------------------------------------------------

            Vector3 firstApexPosition = ResolveApexPosition(
                firstFlipApex,
                restPosition,
                firstFlipHorizontalOffset,
                firstFlipHeight
            );

            float elapsed = 0f;
            float duration = Mathf.Max(0.05f, firstFlipDuration);

            float firstSpinDirection =
                firstFlipClockwise ? -1f : 1f;

            float firstTotalSpin =
                Mathf.Abs(firstFlipSpinDegrees) *
                firstSpinDirection;

            while (elapsed < duration)
            {
                elapsed += FrameDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                if (knife != null)
                {
                    float positionT = EvaluateCurve01(
                        firstFlipPositionCurve,
                        t
                    );

                    // 0 at takeoff, 1 at apex, 0 at landing.
                    float arcFactor =
                        Mathf.Sin(positionT * Mathf.PI);

                    knife.transform.position =
                        Vector3.LerpUnclamped(
                            restPosition,
                            firstApexPosition,
                            arcFactor
                        );

                    float rotationT = EvaluateCurve01(
                        firstFlipRotationCurve,
                        t
                    );

                    Quaternion screenSpin =
                        Quaternion.AngleAxis(
                            firstTotalSpin * rotationT,
                            cameraForward
                        );

                    knife.transform.rotation =
                        screenSpin * restRotation;

                    knife.transform.localScale =
                        targetKnifeScale;
                }

                yield return null;
            }

            SnapKnifeToRestPose(
                knife,
                restPosition,
                restRotation,
                targetKnifeScale
            );

            // -------------------------------------------------
            // First landing squash and short rest
            // -------------------------------------------------

            yield return PlayPillowSquashRoutine(
                targetPillowScale,
                firstLandingDuration,
                0.93f
            );

            float remainingFirstRest = Mathf.Max(
                0f,
                firstRestDuration - firstLandingDuration
            );

            yield return WaitForDuration(remainingFirstRest);

            // -------------------------------------------------
            // Second Flip: Smaller longitudinal barrel roll
            // -------------------------------------------------

            Vector3 secondApexPosition = ResolveApexPosition(
                secondFlipApex,
                restPosition,
                secondFlipHorizontalOffset,
                secondFlipHeight
            );

            elapsed = 0f;
            duration = Mathf.Max(0.05f, secondFlipDuration);

            float secondRollDirection =
                secondFlipClockwise ? -1f : 1f;

            float secondTotalRoll =
                Mathf.Abs(secondFlipRollDegrees) *
                secondRollDirection;

            while (elapsed < duration)
            {
                elapsed += FrameDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                if (knife != null)
                {
                    float positionT = EvaluateCurve01(
                        secondFlipPositionCurve,
                        t
                    );

                    float arcFactor =
                        Mathf.Sin(positionT * Mathf.PI);

                    knife.transform.position =
                        Vector3.LerpUnclamped(
                            restPosition,
                            secondApexPosition,
                            arcFactor
                        );

                    float rotationT = EvaluateCurve01(
                        secondFlipRotationCurve,
                        t
                    );

                    // Barrel roll around handle-to-blade axis.
                    Quaternion barrelRoll =
                        Quaternion.AngleAxis(
                            secondTotalRoll * rotationT,
                            knifeLongitudinalAxis
                        );

                    knife.transform.rotation =
                        barrelRoll * restRotation;

                    knife.transform.localScale =
                        targetKnifeScale;
                }

                yield return null;
            }

            SnapKnifeToRestPose(
                knife,
                restPosition,
                restRotation,
                targetKnifeScale
            );

            // -------------------------------------------------
            // Final landing
            // -------------------------------------------------

            yield return PlayPillowSquashRoutine(
                targetPillowScale,
                finalSettleDuration,
                0.95f
            );

            SnapKnifeToRestPose(
                knife,
                restPosition,
                restRotation,
                targetKnifeScale
            );

            // -------------------------------------------------
            // Celebration
            // -------------------------------------------------

            yield return WaitForDuration(confettiStartDelay);

            if (confettiLeft != null)
            {
                confettiLeft.Play();
            }

            if (confettiRight != null)
            {
                confettiRight.Play();
            }

            if (celebrationVFX != null)
            {
                celebrationVFX.Play();
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayLevelComplete();
            }

            yield return WaitForDuration(confettiDuration);
            yield return WaitForDuration(levelCompletePanelDelay);

            // The old script stopped here and never showed the panel.
            yield return ShowLevelCompletePanelRoutine();
        }

        private Vector3 ResolveApexPosition(
            Transform apex,
            Vector3 restPosition,
            float horizontalOffset,
            float verticalHeight)
        {
            if (apex != null)
            {
                return apex.position;
            }

            Vector3 screenUp =
                presentationCamera != null
                    ? presentationCamera.transform.up
                    : Vector3.up;

            Vector3 screenRight =
                presentationCamera != null
                    ? presentationCamera.transform.right
                    : Vector3.right;

            return restPosition +
                   screenUp * verticalHeight +
                   screenRight * horizontalOffset;
        }

        private static float EvaluateCurve01(
            AnimationCurve curve,
            float normalizedTime)
        {
            float value =
                curve != null
                    ? curve.Evaluate(normalizedTime)
                    : normalizedTime;

            return Mathf.Clamp01(value);
        }

        private void SnapKnifeToRestPose(
            KnifeController knife,
            Vector3 restPosition,
            Quaternion restRotation,
            Vector3 targetKnifeScale)
        {
            if (knife == null)
            {
                return;
            }

            knife.transform.position = restPosition;
            knife.transform.rotation = restRotation;
            knife.transform.localScale = targetKnifeScale;
        }

        private IEnumerator PlayPillowSquashRoutine(
            Vector3 targetScale,
            float duration,
            float minimumYMultiplier)
        {
            if (pillow == null || duration <= 0f)
            {
                yield break;
            }

            float elapsed = 0f;
            duration = Mathf.Max(0.01f, duration);

            while (elapsed < duration)
            {
                elapsed += FrameDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                float yMultiplier;

                if (t < 0.5f)
                {
                    yMultiplier = Mathf.Lerp(
                        1f,
                        minimumYMultiplier,
                        t / 0.5f
                    );
                }
                else
                {
                    yMultiplier = Mathf.Lerp(
                        minimumYMultiplier,
                        1f,
                        (t - 0.5f) / 0.5f
                    );
                }

                pillow.transform.localScale = new Vector3(
                    targetScale.x,
                    targetScale.y * yMultiplier,
                    targetScale.z
                );

                yield return null;
            }

            pillow.transform.localScale = targetScale;
        }

        private IEnumerator WaitForDuration(float duration)
        {
            if (duration <= 0f)
            {
                yield break;
            }

            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += FrameDeltaTime;
                yield return null;
            }
        }

        private IEnumerator ShowLevelCompletePanelRoutine()
        {
            if (levelCompletePanel == null)
            {
                Debug.LogError(
                    "LevelCompletePresentation: LevelCompletePanel reference is missing.",
                    this
                );
                yield break;
            }

            ResolvePanelReferences();

            levelCompletePanel.SetActive(true);
            levelCompletePanel.transform.SetAsLastSibling();

            if (levelCompletePanelCanvasGroup != null)
            {
                levelCompletePanelCanvasGroup.alpha = 0f;
                levelCompletePanelCanvasGroup.interactable = false;
                levelCompletePanelCanvasGroup.blocksRaycasts = false;
            }

            Transform panelTransform =
                levelCompletePanelRect != null
                    ? levelCompletePanelRect
                    : levelCompletePanel.transform;

            panelTransform.localScale =
                levelCompletePanelBaseScale * 0.88f;

            float totalDuration = Mathf.Max(
                0.01f,
                Mathf.Max(
                    levelCompletePanelFadeDuration,
                    levelCompletePanelScaleDuration
                )
            );

            float elapsed = 0f;

            while (elapsed < totalDuration)
            {
                elapsed += FrameDeltaTime;

                float fadeT = Mathf.Clamp01(
                    elapsed /
                    Mathf.Max(0.01f, levelCompletePanelFadeDuration)
                );

                float scaleT = Mathf.Clamp01(
                    elapsed /
                    Mathf.Max(0.01f, levelCompletePanelScaleDuration)
                );

                if (levelCompletePanelCanvasGroup != null)
                {
                    levelCompletePanelCanvasGroup.alpha =
                        Mathf.SmoothStep(0f, 1f, fadeT);
                }

                float scaleMultiplier;

                if (scaleT < 0.65f)
                {
                    scaleMultiplier = Mathf.Lerp(
                        0.88f,
                        1.04f,
                        Mathf.SmoothStep(
                            0f,
                            1f,
                            scaleT / 0.65f
                        )
                    );
                }
                else
                {
                    scaleMultiplier = Mathf.Lerp(
                        1.04f,
                        1f,
                        Mathf.SmoothStep(
                            0f,
                            1f,
                            (scaleT - 0.65f) / 0.35f
                        )
                    );
                }

                panelTransform.localScale =
                    levelCompletePanelBaseScale *
                    scaleMultiplier;

                yield return null;
            }

            panelTransform.localScale =
                levelCompletePanelBaseScale;

            if (levelCompletePanelCanvasGroup != null)
            {
                levelCompletePanelCanvasGroup.alpha = 1f;
                levelCompletePanelCanvasGroup.interactable = true;
                levelCompletePanelCanvasGroup.blocksRaycasts = true;
            }
        }

        private void HideLevelCompletePanelImmediate()
        {
            if (levelCompletePanel == null)
            {
                return;
            }

            ResolvePanelReferences();

            if (levelCompletePanelCanvasGroup != null)
            {
                levelCompletePanelCanvasGroup.alpha = 0f;
                levelCompletePanelCanvasGroup.interactable = false;
                levelCompletePanelCanvasGroup.blocksRaycasts = false;
            }

            if (panelScaleCaptured)
            {
                Transform panelTransform =
                    levelCompletePanelRect != null
                        ? levelCompletePanelRect
                        : levelCompletePanel.transform;

                panelTransform.localScale =
                    levelCompletePanelBaseScale;
            }

            levelCompletePanel.SetActive(false);
        }

        [ContextMenu("Apply Video Reference Timing Defaults")]
        private void ApplyVideoReferenceTimingDefaults()
        {
            pillowAppearDuration = 0.20f;
            initialRestDuration = 0.25f;

            firstFlipDuration = 0.42f;
            firstFlipHeight = 0.54f;
            firstFlipHorizontalOffset = 0.06f;
            firstFlipSpinDegrees = 360f;
            firstFlipClockwise = true;

            firstLandingDuration = 0.08f;
            firstRestDuration = 0.18f;

            secondFlipDuration = 0.38f;
            secondFlipHeight = 0.36f;
            secondFlipHorizontalOffset = 0.04f;
            secondFlipRollDegrees = 720f;
            secondFlipClockwise = true;

            finalSettleDuration = 0.08f;

            confettiStartDelay = 0f;
            confettiDuration = 0.70f;

            levelCompletePanelDelay = 0.15f;
            levelCompletePanelFadeDuration = 0.35f;
            levelCompletePanelScaleDuration = 0.35f;
        }
    }
}