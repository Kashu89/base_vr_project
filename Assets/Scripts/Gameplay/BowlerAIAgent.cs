using System;
using UnityEngine;

/// <summary>
/// World-Class Cricket Bowler AI Agent that analyzes live match scenario variables
/// (Batsman Stance, Batsman Weakness, Current Match State, Previous Ball Delivery & Outcome)
/// and outputs a strict, valid JSON tactical decision consumed directly by BallSpawner.
/// </summary>
public class BowlerAIAgent : MonoBehaviour
{
    [Serializable]
    public class BowlerAIDecision
    {
        public string deliveryType = "Outswing";
        public float speedKmh = 141.5f;
        public string targetLine = "Good Length, Fourth Stump";
        public string tacticalReasoning = "Probing outside off-stump on a good length to test footwork.";
    }

    public static BowlerAIAgent Instance { get; private set; }

    [Header("AI Agent Controls")]
    [Tooltip("When enabled, the AI selects deliveryType, speedKmh, and targetLine before each ball.")]
    public bool aiEnabled = true;
    [Tooltip("If false, respects manual speed chosen on the VR Speed Meter while still picking tactical line/swing.")]
    public bool aiControlsSpeed = true;
    [Tooltip("If enabled, AI can switch between Fast and Spin spells tactically across overs.")]
    public bool allowAutoSpinSpellSwitch = false;

    [Header("Live Input Scenario Variables")]
    public string batsmanStance = "Right-Handed";
    public string batsmanWeakness = "Chasing outside off-stump";
    public string currentMatchState = "Powerplay";
    public string previousDeliveryAndOutcome = "None (Opening Delivery)";

    [Header("Latest AI JSON Output")]
    [TextArea(5, 10)]
    public string lastDecisionJson = "";
    public BowlerAIDecision lastDecision = new BowlerAIDecision();

    public event Action<BowlerAIDecision, string> OnAIDecisionGenerated;

    private BallSpawner.SwingType _prevDeliveryType = BallSpawner.SwingType.Outswing;
    private int _consecutiveOutswingers = 0;
    private int _missesOutsideOff = 0;
    private int _missesOnShortBall = 0;
    private int _boundariesConcededRecently = 0;
    private int _dotBallStreak = 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticInstance()
    {
        Instance = null;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    /// <summary>
    /// Updates scenario memory after each completed ball so the AI adapts to batsman weaknesses.
    /// </summary>
    public void RecordBallOutcome(int runsScored, bool isWicket, string outcomeBanner)
    {
        previousDeliveryAndOutcome = $"{_prevDeliveryType}, {outcomeBanner}";

        if (isWicket)
        {
            batsmanWeakness = "New batsman at crease - vulnerable on the stumps early";
            _boundariesConcededRecently = 0;
            _dotBallStreak = 0;
            return;
        }

        if (runsScored >= 4)
        {
            _boundariesConcededRecently++;
            _dotBallStreak = 0;
            batsmanWeakness = "Aggressive boundary hitter - deceive with cutter or pace change";
        }
        else if (runsScored == 0)
        {
            _dotBallStreak++;
            _boundariesConcededRecently = Mathf.Max(0, _boundariesConcededRecently - 1);

            if (_prevDeliveryType == BallSpawner.SwingType.Outswing || _prevDeliveryType == BallSpawner.SwingType.Outcutter)
            {
                _missesOutsideOff++;
                if (_missesOutsideOff >= 2)
                {
                    batsmanWeakness = "Chasing outside off-stump - set up for sharp Inswing/Incutter";
                }
            }
            else if (lastDecision != null && lastDecision.targetLine.Contains("Short"))
            {
                _missesOnShortBall++;
                if (_missesOnShortBall >= 1)
                {
                    batsmanWeakness = "Struggling against short balls and high bounce";
                }
            }
        }
        else
        {
            _dotBallStreak = 0;
        }
    }

    /// <summary>
    /// Evaluates current scenario variables, generates a valid JSON decision, and applies it to BallSpawner.
    /// </summary>
    public string PlanAndApplyNextDelivery(BallSpawner spawner, BowlerController bowler = null)
    {
        if (!aiEnabled || spawner == null) return lastDecisionJson;

        RefreshScenarioVariables(spawner);

        bool bowlSpin = DetermineSpinVsFast(bowler);
        BowlerAIDecision decision = bowlSpin ? DecideSpinDelivery() : DecideFastDelivery();

        // Enforce strict prompt speed constraints: Fast >= 130..155 (never <100), Spin <= 75..98 (never >100)
        if (bowlSpin)
        {
            decision.speedKmh = Mathf.Round(Mathf.Clamp(decision.speedKmh, 75f, 98f) * 10f) / 10f;
        }
        else
        {
            decision.speedKmh = Mathf.Round(Mathf.Clamp(decision.speedKmh, 130f, 155f) * 10f) / 10f;
        }

        string json = JsonUtility.ToJson(decision, true);
        ApplyJsonDecision(json, spawner);
        return json;
    }

    /// <summary>
    /// Parses a valid Bowler AI JSON payload (either built-in or from an external LLM)
    /// and applies exact deliveryType, speedKmh, and targetLine to BallSpawner.
    /// </summary>
    public bool ApplyJsonDecision(string jsonPayload, BallSpawner spawner)
    {
        if (string.IsNullOrWhiteSpace(jsonPayload) || spawner == null) return false;

        BowlerAIDecision parsed;
        try
        {
            parsed = JsonUtility.FromJson<BowlerAIDecision>(jsonPayload);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[BowlerAIAgent] Invalid JSON payload: {ex.Message}");
            return false;
        }

        if (parsed == null || string.IsNullOrEmpty(parsed.deliveryType)) return false;

        if (!Enum.TryParse(parsed.deliveryType, true, out BallSpawner.SwingType parsedSwing))
        {
            parsedSwing = BallSpawner.SwingType.Outswing;
            parsed.deliveryType = parsedSwing.ToString();
        }

        // Enforce hard speed guardrails (<100 spin, >100 fast)
        bool isSpin = BallSpawner.IsSpinDelivery(parsedSwing);
        parsed.speedKmh = isSpin
            ? Mathf.Clamp(parsed.speedKmh, 75f, 98f)
            : Mathf.Clamp(parsed.speedKmh, 130f, 155f);

        ParseTargetLineString(parsed.targetLine, out BallSpawner.DeliveryLength len, out BallSpawner.DeliveryLine line, out float offset);

        float speedToApply = aiControlsSpeed ? parsed.speedKmh : spawner.deliverySpeedKmh;
        if (!aiControlsSpeed)
        {
            // Keep manual Speed Meter choice if same tactical class, else clamp safely
            speedToApply = isSpin ? Mathf.Clamp(speedToApply, 75f, 98f) : Mathf.Clamp(speedToApply, 105f, 155f);
        }

        spawner.ApplyAIDeliveryParameters(parsedSwing, speedToApply, len, line, offset);

        _prevDeliveryType = parsedSwing;
        if (parsedSwing == BallSpawner.SwingType.Outswing) _consecutiveOutswingers++;
        else _consecutiveOutswingers = 0;

        lastDecision = parsed;
        lastDecisionJson = JsonUtility.ToJson(parsed, true);

        Debug.Log($"<color=cyan>[BowlerAIAgent JSON]</color>\n{lastDecisionJson}");
        OnAIDecisionGenerated?.Invoke(lastDecision, lastDecisionJson);
        return true;
    }

    private void RefreshScenarioVariables(BallSpawner spawner)
    {
        batsmanStance = spawner.IsLeftHandedBatsman ? "Left-Handed" : "Right-Handed";

        var gm = CricketGameManager.Instance;
        if (gm != null)
        {
            int over = gm.ballsBowled / 6;
            if (over <= 1) currentMatchState = "Powerplay";
            else if (over <= 3) currentMatchState = "Middle Overs";
            else currentMatchState = "Death Overs";
        }
    }

    private bool DetermineSpinVsFast(BowlerController bowler)
    {
        if (bowler != null)
        {
            if (allowAutoSpinSpellSwitch && CricketGameManager.Instance != null)
            {
                int over = CricketGameManager.Instance.ballsBowled / 6;
                bool spinOver = (over % 2 == 1);
                var desiredStyle = spinOver ? BowlerController.BowlerStyle.RightArmSpin : BowlerController.BowlerStyle.RightArmFast;
                if (bowler.bowlerStyle != desiredStyle && !bowler.IsBowling)
                {
                    bowler.SetBowlerStyle(desiredStyle);
                }
            }
            return bowler.IsSpinBowler;
        }
        return false;
    }

    private BowlerAIDecision DecideFastDelivery()
    {
        string sideLabel = batsmanStance == "Left-Handed" ? "LHB" : "RHB";

        // 1. Classic setup: after 2 outswingers outside off, spear an Inswing or Incutter at the stumps!
        if (_consecutiveOutswingers >= 2 || batsmanWeakness.Contains("set up for sharp Inswing"))
        {
            bool useIncutter = UnityEngine.Random.value > 0.5f;
            return new BowlerAIDecision
            {
                deliveryType = useIncutter ? "Incutter" : "Inswing",
                speedKmh = UnityEngine.Random.Range(141.0f, 147.5f),
                targetLine = "Good Length, Middle & Off Stump",
                tacticalReasoning = $"After drawing the {sideLabel} batsman across outside off-stump, attacking the stumps and pads sharply via {(useIncutter ? "an off-the-seam incutter" : "a booming inswinger")}."
            };
        }

        // 2. Death overs or boundary counter-attack: ReverseSwing yorker or deceptive Outcutter
        if (currentMatchState == "Death Overs" || _boundariesConcededRecently > 0)
        {
            if (UnityEngine.Random.value < 0.55f)
            {
                return new BowlerAIDecision
                {
                    deliveryType = "ReverseSwing",
                    speedKmh = UnityEngine.Random.Range(146.0f, 153.5f),
                    targetLine = "Yorker, Base of Middle Stump",
                    tacticalReasoning = $"In {currentMatchState} after boundary pressure, firing a high-pace late reverse-swinging yorker at the base of the stumps to deny elevation."
                };
            }
            return new BowlerAIDecision
            {
                deliveryType = "Outcutter",
                speedKmh = UnityEngine.Random.Range(132.5f, 138.5f),
                targetLine = "Good Length, Wide Outside Off",
                tacticalReasoning = "Batsman is looking to swing hard; rolling fingers across the seam for an outcutter away from the hitting arc to force a mistimed edge."
            };
        }

        // 3. Short-ball weakness or surprise bouncer on dot-ball buildup
        if (batsmanWeakness.Contains("short balls") || (_dotBallStreak >= 2 && UnityEngine.Random.value < 0.45f))
        {
            return new BowlerAIDecision
            {
                deliveryType = "SeamStraight",
                speedKmh = UnityEngine.Random.Range(145.0f, 152.0f),
                targetLine = "Short Bouncer, Off Stump Channel",
                tacticalReasoning = "Exploiting back-foot uncertainty with a heavy hit-the-deck straight-seam bouncer on the off-stump channel."
            };
        }

        // 4. Default probing channel: Outswing on 4th stump or surprise Inswing full ball
        if (UnityEngine.Random.value < 0.68f)
        {
            return new BowlerAIDecision
            {
                deliveryType = "Outswing",
                speedKmh = UnityEngine.Random.Range(138.0f, 144.5f),
                targetLine = "Good Length, Fourth Stump",
                tacticalReasoning = $"Probing the {sideLabel} fourth-stump corridor with classic outswing to test front-foot judgement and induce an outside edge."
            };
        }

        return new BowlerAIDecision
        {
            deliveryType = "Inswing",
            speedKmh = UnityEngine.Random.Range(140.5f, 146.0f),
            targetLine = "Full Pitch, Middle & Off Stump",
            tacticalReasoning = $"Pitching full on the stumps and swinging the ball back sharply toward the {sideLabel} batsman's wickets."
        };
    }

    private BowlerAIDecision DecideSpinDelivery()
    {
        float roll = UnityEngine.Random.value;

        if (_boundariesConcededRecently > 0 || roll < 0.22f)
        {
            return new BowlerAIDecision
            {
                deliveryType = "Flipper",
                speedKmh = UnityEngine.Random.Range(90.0f, 96.5f),
                targetLine = "Full Length, Middle Stump",
                tacticalReasoning = "Pushing through a quicker back-spinning flipper that skids low onto the stumps before the batsman can complete a back-foot pull."
            };
        }

        if (_dotBallStreak >= 1 && roll < 0.46f)
        {
            return new BowlerAIDecision
            {
                deliveryType = "Googly",
                speedKmh = UnityEngine.Random.Range(82.0f, 89.0f),
                targetLine = "Good Length, Off Stump",
                tacticalReasoning = "Disguising a wrong'un (Googly) turning sharply inward through the gate after setting the batsman up for spin away."
            };
        }

        if (roll < 0.68f)
        {
            return new BowlerAIDecision
            {
                deliveryType = "LegSpin",
                speedKmh = UnityEngine.Random.Range(79.0f, 87.5f),
                targetLine = "Good Length, Middle & Off",
                tacticalReasoning = "Flighting a classic leg-break pitching on middle-and-off and ripping sharply toward the outside edge."
            };
        }

        if (roll < 0.86f)
        {
            return new BowlerAIDecision
            {
                deliveryType = "OffSpin",
                speedKmh = UnityEngine.Random.Range(83.0f, 91.0f),
                targetLine = "Good Length, Outside Off",
                tacticalReasoning = "Drawing the batsman forward outside off with sharp off-break turn back toward the top of middle stump."
            };
        }

        return new BowlerAIDecision
        {
            deliveryType = "TopSpin",
            speedKmh = UnityEngine.Random.Range(81.0f, 88.5f),
            targetLine = "Good Length, Off Stump",
            tacticalReasoning = "Applying heavy overspin so the ball dips deceptively short of the batsman's reach and kicks up with extra bounce."
        };
    }

    private static void ParseTargetLineString(
        string targetLineText,
        out BallSpawner.DeliveryLength length,
        out BallSpawner.DeliveryLine line,
        out float offset)
    {
        length = BallSpawner.DeliveryLength.Good;
        line = BallSpawner.DeliveryLine.OutsideOff;
        offset = 0f;

        if (string.IsNullOrEmpty(targetLineText)) return;
        string lower = targetLineText.ToLowerInvariant();

        // Parse Length
        if (lower.Contains("yorker")) length = BallSpawner.DeliveryLength.Yorker;
        else if (lower.Contains("short") || lower.Contains("bouncer")) length = BallSpawner.DeliveryLength.Short;
        else if (lower.Contains("full")) length = BallSpawner.DeliveryLength.Full;
        else length = BallSpawner.DeliveryLength.Good;

        // Parse Line
        if (lower.Contains("wide outside off"))
        {
            line = BallSpawner.DeliveryLine.OutsideOff;
            offset = 0.14f;
        }
        else if (lower.Contains("fourth stump") || lower.Contains("outside off"))
        {
            line = BallSpawner.DeliveryLine.OutsideOff;
            offset = 0.0f;
        }
        else if (lower.Contains("leg") || lower.Contains("body"))
        {
            line = BallSpawner.DeliveryLine.LegSide;
            offset = 0.0f;
        }
        else
        {
            line = BallSpawner.DeliveryLine.Stumps;
            offset = 0.0f;
        }
    }
}
