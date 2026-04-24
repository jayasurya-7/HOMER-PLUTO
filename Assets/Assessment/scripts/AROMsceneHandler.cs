using System.Collections.Generic;
using UnityEngine;
using TMPro;
using TS.DoubleSlider;
using Mono.Cecil.Cil;
using UnityEngine.SceneManagement;


public class AROMsceneHandler : MonoBehaviour
{
    enum AssessStates
    {
        INIT,
        ASSESS,
        AROM_LOCKED
    };
    private bool isButtonPressed = false;
    public TMP_Text lText;
    public TMP_Text rText;
    public TMP_Text insText;
    public TMP_Text cText;
    public TMP_Text relaxText;
    public TMP_Text feedbackText;
    public TMP_Text jointAngle;
    public TMP_Text jointAngleHoc;
    public TMP_Text directionArrow; // "→" or "←"
    private int _linx, _rinx;
    private float _tmin = 0f, _tmax  =0f;

    public GameObject nextButton;
    public GameObject startButton;
    public GameObject CurrPositioncursor;
    public GameObject CurrPositioncursorHoc;
    public UnityEngine.UI.Image aromLockedImage; // Reference to change background color

    private AssessStates _state;

    private float angLimit;
public DoubleSlider aromSlider;
    public DoubleSlider aromSliderHOC;
    public bool isSelected = false;
    public UnityEngine.UI.Toggle therapistSetToggle;

    public assessmentSceneHandler panelControl;

    private bool therapistSetsRange = false;

    private List<string[]> DirectionText = new List<string[]>
     {
         new string[] { "Flexion", "Extension" },
         new string[] { "Ulnar Dev", "Radial Dev" },
         new string[] { "Pronation", "Supination" },
         new string[] { "Open", "Open"},
         new string[] { "", "" },
         new string[] { "", "" }
     };


     // --- REAL-TIME TRACKING ---
    private float lastAngle = 0f;
    private float lastDirection = 0f;

    private float forwardLimit = 0f;
    private float backwardLimit = 0f;

private int forwardReversals = 0;
    private int backwardReversals = 0;

    // Hybrid adaptive threshold parameters
    private const float THRESHOLD_MIN = 2f;      // Minimum threshold (filters jitter)
    private const float THRESHOLD_MAX = 15f;     // Maximum threshold (prevents false reversals)
    private const float THRESHOLD_PERCENT = 0.15f; // 15% of range

    private float directionThreshold = 2f;

    // Post-confirmation validation: track if patient can reach both points after AROM is locked
    private int postConfirmForwardReversals = 0;
    private int postConfirmBackwardReversals = 0;
    private float lockedMinPoint = 0f;
    private float lockedMaxPoint = 0f;

    void Start()
    {
        // Initialize the assessment data.
        //AppData.assessData = new AssessmentData(AppData.selectedMechanism, AppData.trainingSide);
        AppLogger.LogInfo(
            $"ROM data loaded for mechanism {AppData.Instance.selectedMechanism.name}: "
            + $"AROM [{AppData.Instance.selectedMechanism.oldRom.aromMin}, "
            + $"{AppData.Instance.selectedMechanism.oldRom.aromMax}], "
            + $"PROM [{AppData.Instance.selectedMechanism.oldRom.promMin}, " 
            + $"  {AppData.Instance.selectedMechanism.oldRom.promMax}]"
        );
        InitializeAssessment();
    }

public void InitializeAssessment()
    {
        // Disable control.
        PlutoComm.setControlType("NONE");

        // Disble the button to move to the next assessment.
        nextButton.SetActive(false);

        // Reset image color
        if (aromLockedImage != null)
            // aromLockedImage.color = Color.white;

        // Update the min and max values.
        angLimit = AppData.Instance.selectedMechanism.IsMechanism("HOC") ? PlutoComm.CALIBANGLE[PlutoComm.mechanism] +10.0f: PlutoComm.MECHOFFSETVALUE[PlutoComm.mechanism]+10.0f;
        aromSlider.Setup(-angLimit, angLimit, AppData.Instance.selectedMechanism.oldRom.aromMin, AppData.Instance.selectedMechanism.oldRom.aromMax);
        aromSlider.minAng = 0;
        aromSlider.maxAng = 0;

        // Update central text.
        cText.gameObject.SetActive(AppData.Instance.selectedMechanism.IsMechanism("HOC"));
        cText.text = AppData.Instance.selectedMechanism.IsMechanism("HOC") ? "Closed" : "";

        // Update the left and right text.
        (_rinx, _linx) = AppData.Instance.IsTrainingSide("RIGHT") ? (1, 0) : (0, 1);
        rText.text = DirectionText[PlutoComm.mechanism - 1][_rinx];
        lText.text = DirectionText[PlutoComm.mechanism - 1][_linx];

        // Set the state to INIT.
        _state = AssessStates.INIT;
        
// Attach callback for PLUTO button release.
        PlutoComm.OnButtonReleased += OnPlutoButtonReleased;

        // Attach callback for therapist set toggle
        if (therapistSetToggle != null)
        {
            therapistSetToggle.onValueChanged.AddListener(OnTherapistSetToggleChanged);
            therapistSetToggle.isOn = false;
            therapistSetsRange = false;
        }

        UpdateStatusText();
    }

    private void DisablearomGameObjects()
    {
        startButton.SetActive(false);
        nextButton.SetActive(false);
    }

    public void OnStartButtonClick()
    {
        startAssessment();
        startButton.SetActive(false);
        nextButton.SetActive(true);
    }

    void Update()
    {
        // jointAngle.text = ((int)PlutoComm.angle).ToString();
        // jointAngleHoc.text = ((int)PlutoComm.getHOCDisplay(PlutoComm.angle)).ToString();

        if (isSelected)
        {
            runaAssessmentStateMachine();
            UpdateStatusText();
        }
        else
        {
            if (AppData.Instance.selectedMechanism.IsMechanism("HOC"))
            {
                float currentMinCM = ConvertToCM(aromSlider.minAng);
                float currentMaxCM = ConvertToCM(aromSlider.maxAng);
                relaxText.text = "Assessment Completed \n"
                                 + FormatRelaxText(AppData.Instance.selectedMechanism.oldRom.aromMin, AppData.Instance.selectedMechanism.oldRom.aromMax) 
                                 + "Current AROM: " + currentMinCM.ToString("0.0") + "cm : " 
                                 + currentMaxCM.ToString("0.0") + "cm (Aperture: "
                                 + Mathf.Abs(currentMaxCM - currentMinCM).ToString("0.0") + "cm)\n";
            }
            else
            {
                relaxText.text = "Assessment Completed \n"
                                 + FormatRelaxText(AppData.Instance.selectedMechanism.oldRom.aromMin, AppData.Instance.selectedMechanism.oldRom.aromMax)
                                 + "|| " + "Current AROM: " + (int)aromSlider.minAng + " : "
                                 + (int)aromSlider.maxAng + " (" + (int)(aromSlider.maxAng - aromSlider.minAng) + "°)\n";
            }
        }
    }

void runaAssessmentStateMachine()
    {
        CurrPositioncursor.SetActive(true);
        CurrPositioncursorHoc.SetActive(AppData.Instance.selectedMechanism.IsMechanism("HOC"));
        switch (_state)
        {
            case AssessStates.INIT:
                startButton.SetActive(true);

                // Only respond to button press in INIT state
                if (isButtonPressed || Input.GetKeyDown(KeyCode.Return))
                {
                    startAssessment();
                    isButtonPressed = false;
                }
                relaxText.text = FormatRelaxText(AppData.Instance.selectedMechanism.oldRom.promMin, AppData.Instance.selectedMechanism.oldRom.promMax);
                break;
            case AssessStates.ASSESS:
                TrackAROMWithFeedback();
                _tmin = aromSlider.minAng;
                _tmax = aromSlider.maxAng;
                startButton.SetActive(false);

                // Show current exploration status
                float assessMin = aromSlider.minAng;
                float assessMax = aromSlider.maxAng;
                float assessDisplayMin = AppData.Instance.selectedMechanism.IsMechanism("HOC") ? ConvertToCM(assessMin) : assessMin;
                float assessDisplayMax = AppData.Instance.selectedMechanism.IsMechanism("HOC") ? ConvertToCM(assessMax) : assessMax;
                string assessUnit = AppData.Instance.selectedMechanism.IsMechanism("HOC") ? "cm" : "°";
                string assessDirectionStatus = $"Max {forwardReversals}/2 | Min {backwardReversals}/2";

                relaxText.text = $"Exploring AROM\n"
                    + $"Min: {assessDisplayMin:F1}{assessUnit} | Max: {assessDisplayMax:F1}{assessUnit}\n"
                    + $"Reach both points 2x: {assessDirectionStatus}";

                // In therapist mode, skip movement requirement; otherwise require 2x touches
                bool bothPointsReached2x = therapistSetsRange || (forwardReversals >= 2 && backwardReversals >= 2);
                // nextButton.SetActive(bothPointsReached2x);

                // Only transition on button press if criteria is met
                if (isButtonPressed || Input.GetKeyDown(KeyCode.Return))
                {
                    if (bothPointsReached2x)
                    {
                        _state = AssessStates.AROM_LOCKED;
                        aromSlider.UpdateMinMaxvalues = false;
                    }
                    isButtonPressed = false;
                }
                break;
            case AssessStates.AROM_LOCKED:
                startButton.SetActive(false);

                float currentMin = aromSlider.minAng;
                float currentMax = aromSlider.maxAng;
                string unit = AppData.Instance.selectedMechanism.IsMechanism("HOC") ? "cm" : "°";
                float displayMin = AppData.Instance.selectedMechanism.IsMechanism("HOC") ? ConvertToCM(currentMin) : currentMin;
                float displayMax = AppData.Instance.selectedMechanism.IsMechanism("HOC") ? ConvertToCM(currentMax) : currentMax;

                // Track patient reaching both endpoints after AROM is locked
                TrackPostConfirmationReach(currentMin, currentMax);

                // Check if both directions were reached (2 times in ASSESS) or therapist is setting the range
                bool bothDirectionsReached = therapistSetsRange || (forwardReversals >= 2 && backwardReversals >= 2);
                // In AROM_LOCKED state, check if patient can reach both points just once (1 time each)
                bool bothPointsReachedPostConfirm = therapistSetsRange || (postConfirmForwardReversals >= 1 && postConfirmBackwardReversals >= 1);

                if (bothDirectionsReached && bothPointsReachedPostConfirm)
                {
                    // Green/blue background color when ready to proceed
                    if (aromLockedImage != null)
                        aromLockedImage.color = therapistSetsRange ? new Color(0.3f, 0.5f, 0.9f) : new Color(0.2f, 0.8f, 0.3f); // Blue for therapist mode, Green for patient

                    // Text colors: white for good contrast
                    if (relaxText != null)
                        relaxText.color = Color.white;
                    if (feedbackText != null)
                        feedbackText.color = Color.white;
                    if (directionArrow != null)
                        directionArrow.color = Color.white;
                    if (lText != null)
                        lText.color = Color.white;
                    if (rText != null)
                        rText.color = Color.white;
                    if (insText != null)
                        insText.color = Color.white;
                    if (cText != null)
                        cText.color = Color.white;
                    if (jointAngle != null)
                        jointAngle.color = Color.white;
                    if (jointAngleHoc != null)
                        jointAngleHoc.color = Color.white;

                    feedbackText.text="";
                    directionArrow.text="";
                    string confirmMsg = therapistSetsRange ? "Therapist-Guided Mode" : "AROM Confirmed!";
                    relaxText.text = $"{confirmMsg}\n"
                        + $"Min: {displayMin:F1}{unit} | Max: {displayMax:F1}{unit}\n"
                        + $"Range: {(displayMax - displayMin):F1}{unit}\n"
                        + "Press FINISH";
                    nextButton.SetActive(true);
                }
                else
                {
                    // Orange background color when need to reach both points
                    if (aromLockedImage != null)
                        aromLockedImage.color = new Color(1f, 0.65f, 0f); // Orange

                    // Text colors: dark/black for contrast with orange background
                    if (relaxText != null)
                        relaxText.color = Color.black;
                    if (feedbackText != null)
                        feedbackText.color = Color.black;
                    if (directionArrow != null)
                        directionArrow.color = Color.black;
                    if (lText != null)
                        lText.color = Color.black;
                    if (rText != null)
                        rText.color = Color.black;
                    if (insText != null)
                        insText.color = Color.black;
                    if (cText != null)
                        cText.color = Color.black;
                    if (jointAngle != null)
                        jointAngle.color = Color.black;
                    if (jointAngleHoc != null)
                        jointAngleHoc.color = Color.black;

                    // Check which specific point is missing (initial or post-confirmation)
                    bool initialForwardReached = forwardReversals >= 2;
                    bool initialBackwardReached = backwardReversals >= 2;
                    bool postForwardReached = postConfirmForwardReversals >= 2;
                    bool postBackwardReached = postConfirmBackwardReversals >= 2;

                    string instruction;
                    if (therapistSetsRange)
                        instruction = "Therapist-guided mode";
                    else if (!initialForwardReached || !initialBackwardReached)
                        instruction = $"Reach both points 2x each: Max {forwardReversals}/2 | Min {backwardReversals}/2";
                    else if (!postForwardReached && !postBackwardReached)
                        instruction = $"Confirm by reaching both points 2x again: Max {postConfirmForwardReversals}/2 | Min {postConfirmBackwardReversals}/2";
                    else if (postForwardReached && !postBackwardReached)
                        instruction = $"Reach Min Point again {postConfirmBackwardReversals}/1 <--";
                    else if (!postForwardReached && postBackwardReached)
                        instruction = $"Reach Max Point again {postConfirmForwardReversals}/1 -->";
                    else
                        instruction = "Keep moving both ways";

                    relaxText.text = $"AROM Not Complete\n"
                        + $"Min: {displayMin:F1}{unit} | Max: {displayMax:F1}{unit}\n"
                        + instruction;

                    feedbackText.text="";
                    directionArrow.text="";
                    nextButton.SetActive(false);
                }

                // Only allow proceed if criteria met
                if (isButtonPressed || Input.GetKeyDown(KeyCode.Return))
                {
                    if (bothDirectionsReached && bothPointsReachedPostConfirm)
                    {
                        OnNextButtonClick();
                        nextButton.SetActive(false);
                        DisablearomGameObjects();
                        // Reset image color for next time
                        if (aromLockedImage != null)
                            aromLockedImage.color = new Color(0, 55, 52, 1);
                    }
                    // Always clear button press flag after handling it
                    isButtonPressed = false;
                }
                break;
        }
    }

public void OnRedoAromClick()
    {
        _state = AssessStates.INIT;
        isButtonPressed = false;

        InitializeAssessment();

        UpdateStatusText();
        panelControl.SelectAROM();
        AppData.Instance.selectedMechanism.ResetPromValues();
        
        // Reset image color
        if (aromLockedImage != null)
            aromLockedImage.color = Color.white;

        // Reset therapist toggle
        if (therapistSetToggle != null)
        {
            therapistSetToggle.isOn = false;
            therapistSetsRange = false;
        }
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void OnPlutoButtonReleased()
    {
        isButtonPressed = true;
    }

    private void OnTherapistSetToggleChanged(bool isOn)
    {
        therapistSetsRange = isOn;
    }

    private float ConvertToCM(float value) => Mathf.Abs(Mathf.Deg2Rad * value * 6f);

    public void OnNextButtonClick()
    {
        OnSaveClick();
        panelControl.SelectpROM();
        DisablearomGameObjects();

    }
    public void OnrestartButtonClick()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

public void OnSaveClick()
    {
        _tmin = (aromSlider.minAng < -angLimit) ? -angLimit : aromSlider.minAng;
        _tmax = (aromSlider.maxAng > angLimit) ? angLimit : aromSlider.maxAng;
// Update new PROM
        AppData.Instance.selectedMechanism.SetNewAromValues(_tmin, _tmax);
        AppData.Instance.selectedMechanism.SetAromTherapistSet(therapistSetsRange);
        nextButton.SetActive(false);
        aromSlider.UpdateMinMaxvalues = false;
        CurrPositioncursor.SetActive(false);
        CurrPositioncursorHoc.SetActive(false);
        
        // Reset image color
        if (aromLockedImage != null)
            aromLockedImage.color =  new Color(0,55,52,1);
    }

    private string FormatRelaxText(float min, float max)
    {
        return AppData.Instance.selectedMechanism.IsMechanism("HOC") ?
            $"Prev AROM: {ConvertToCM(min).ToString("0.0")}cm : {ConvertToCM(max).ToString("0.0")}cm (Aperture: {ConvertToCM(max - min).ToString("0.0")}cm)" :
            $"Prev AROM: {(int)min} : {(int)max} ({(int)(max - min)}°)";
    }

    // public void startAssessment()
    // {
    //     _state = AssessStates.ASSESS;
    //     aromSlider.minAng = 0;
    //     aromSlider.maxAng = 0;
    //     aromSlider.startAssessment(PlutoComm.angle);
    //     aromSlider.UpdateMinMaxvalues = true;
    // }

public void startAssessment()
    {
        _state = AssessStates.ASSESS;

        float startAngle = PlutoComm.angle;

        lastAngle = startAngle;
        forwardLimit = startAngle;
        backwardLimit = startAngle;
        lastDirection = 0;

        forwardReversals = 0;
        backwardReversals = 0;

        // Reset post-confirmation tracking
        postConfirmForwardReversals = 0;
        postConfirmBackwardReversals = 0;
        lockedMinPoint = 0f;
        lockedMaxPoint = 0f;

        // Initialize threshold to minimum
        directionThreshold = THRESHOLD_MIN;

        aromSlider.minAng = startAngle;
        aromSlider.maxAng = startAngle;

        aromSlider.startAssessment(startAngle);
        aromSlider.UpdateMinMaxvalues = true;
    }

void TrackAROMWithFeedback()
{
    float currentAngle = PlutoComm.angle;
    float delta = currentAngle - lastAngle;

    if (Mathf.Abs(delta) < directionThreshold)
        return;

    float currentDirection = Mathf.Sign(delta);

    // ===== DIRECTION UI =====
    if (directionArrow != null)
        directionArrow.text = currentDirection > 0 ? "→" : "←";

    // ===== REVERSAL DETECTION =====
    if (lastDirection != 0 && currentDirection != lastDirection)
    {
        if (lastDirection > 0)
        {
            forwardLimit = lastAngle;
            forwardReversals++;
        }
        else
        {
            backwardLimit = lastAngle;
            backwardReversals++;
        }
    }

    lastDirection = currentDirection;
    lastAngle = currentAngle;

    // ===== UPDATE AROM RANGE =====
    aromSlider.minAng = backwardLimit;
    aromSlider.maxAng = forwardLimit;

    // Directly update the slider visuals
    aromSlider.SliderMin.setSliderVal(backwardLimit);
    aromSlider.SliderMax.setSliderVal(forwardLimit);

    // ===== UPDATE ADAPTIVE THRESHOLD =====
    float currentRange = forwardLimit - backwardLimit;
    directionThreshold = Mathf.Clamp(currentRange * THRESHOLD_PERCENT, THRESHOLD_MIN, THRESHOLD_MAX);

    // ===== REAL-TIME FEEDBACK =====
    UpdateRealtimeFeedback(currentDirection, currentAngle);
}

void TrackPostConfirmationReach(float currentMin, float currentMax)
{
    // Only track post-confirmation reaches if we're in AROM_LOCKED state
    // Store locked points on first entry
    if (postConfirmForwardReversals == 0 && postConfirmBackwardReversals == 0)
    {
        lockedMinPoint = currentMin;
        lockedMaxPoint = currentMax;
    }

    float currentAngle = PlutoComm.angle;

    // Check if patient has moved to/beyond the locked min point (backward direction)
    // Allow up to 2 reaches
    if (currentAngle <= lockedMinPoint && postConfirmBackwardReversals < 2)
    {
        postConfirmBackwardReversals++;
    }

    // Check if patient has moved to/beyond the locked max point (forward direction)
    // Allow up to 2 reaches
    if (currentAngle >= lockedMaxPoint && postConfirmForwardReversals < 2)
    {
        postConfirmForwardReversals++;
    }
}
void UpdateRealtimeFeedback(float direction, float currentAngle)
{
    if (feedbackText == null) return;

    float forwardGap = Mathf.Abs(forwardLimit - currentAngle);
    float backwardGap = Mathf.Abs(currentAngle - backwardLimit);
    string unit = AppData.Instance.selectedMechanism.IsMechanism("HOC") ? "cm" : "°";

    // Check which points are reached (need 2 reaches each)
    bool forwardReached = forwardReversals >= 2;
    bool backwardReached = backwardReversals >= 2;

    // Both directions reached 2x each
    if (forwardReached && backwardReached)
    {
        feedbackText.text = "Both points reached 2x!\nPress button to confirm";
        return;
    }

    // Guide to unreached direction
    if (direction > 0) // moving forward (positive direction)
    {
        if (forwardReached && !backwardReached)
            feedbackText.text = $"Max reached {forwardReversals}/2!\nNow reach min {backwardReversals}/2 <--";
        else if (!forwardReached)
            feedbackText.text = forwardGap < 5f ? $"Good! Go back {forwardReversals}/2 <--" : $"Go forward {forwardReversals}/2 -->";
        else
            feedbackText.text = "Keep oscillating!";
    }
    else // moving backward (negative direction)
    {
        if (backwardReached && !forwardReached)
            feedbackText.text = $"Min reached {backwardReversals}/2!\nNow reach max {forwardReversals}/2 -->";
        else if (!backwardReached)
            feedbackText.text = backwardGap < 5f ? $"Good! Go forward {backwardReversals}/2 -->" : $"Go backward {backwardReversals}/2 <--";
        else
            feedbackText.text = "Keep oscillating!";
    }

    // Small range warning
    if (forwardReached && backwardReached && Mathf.Abs(forwardLimit - backwardLimit) < 10f)
    {
        feedbackText.text = "Try wider range!";
    }
}
    private void UpdateStatusText()
    {
        if (AppData.Instance.selectedMechanism.IsMechanism("HOC") == false)
        {
            jointAngle.text = (PlutoComm.angle).ToString("0.0");
        }
        else
        {
            // jointAngle.text = "Aperture" + ConvertToCM(PlutoComm.angle).ToString("0.0") + "cm";
            // jointAngleHoc.text = "Aperture" + ConvertToCM(PlutoComm.angle).ToString("0.0") + "cm";
        }
    }
}
