using UnityEngine;

/// <summary>
/// Static class to generate and serve all dialogue scenes defined in the GDD
/// as ScriptableObjects at runtime to avoid needing external JSON files.
/// </summary>
public static class AllDialogueScenes
{
    /// <summary>
    /// Retrieves a generated DialogueData object based on the scene ID.
    /// </summary>
    public static DialogueData GetDialogueData(string sceneId)
    {
        DialogueData data = ScriptableObject.CreateInstance<DialogueData>();
        data.sceneId = sceneId;

        switch (sceneId)
        {
            case "Scene0_Opening":
                data.sceneTitleText = "Opening";
                data.lines = new DialogueData.DialogueLine[]
                {
                    new DialogueData.DialogueLine { speakerName = "Kade", dialogueText = "This conduit's been flagged for replacement for eight months. I logged it four times.", isLeftSide = true },
                    new DialogueData.DialogueLine { speakerName = "Foreman Lang", dialogueText = "The report says operator error, Kade. That's what it says.", isLeftSide = false },
                    new DialogueData.DialogueLine { speakerName = "Kade", dialogueText = "You signed that.", isLeftSide = true },
                    new DialogueData.DialogueLine { speakerName = "Foreman Lang", dialogueText = "I signed what I was told to sign.", isLeftSide = false },
                    new DialogueData.DialogueLine { speakerName = "Dez", dialogueText = "Rough morning.", isLeftSide = false },
                    new DialogueData.DialogueLine { speakerName = "Kade", dialogueText = "Who are you?", isLeftSide = true },
                    new DialogueData.DialogueLine { speakerName = "Dez", dialogueText = "Someone who knows exactly how much a maintenance contract buyout costs, and exactly how fast you can earn it in the Circuit. Your sister still owes a debt too, doesn't she?", isLeftSide = false },
                    new DialogueData.DialogueLine { speakerName = "Kade", dialogueText = "Leave her out of this.", isLeftSide = true },
                    new DialogueData.DialogueLine { speakerName = "Dez", dialogueText = "That's not up to me. That's up to whoever's pulling strings upstairs. Fight, and you both stay safe. Don't, and I can't promise anything.", isLeftSide = false },
                    new DialogueData.DialogueLine { speakerName = "Kade", dialogueText = "Fine. Get me in.", isLeftSide = true }
                };
                break;
            case "Scene1_AfterRourke":
                data.sceneTitleText = "After Defeating Rourke";
                data.lines = new DialogueData.DialogueLine[]
                {
                    new DialogueData.DialogueLine { speakerName = "Dez", dialogueText = "Not bad for a mechanic. Rourke's been undefeated for six months.", isLeftSide = false },
                    new DialogueData.DialogueLine { speakerName = "Kade", dialogueText = "He hits like a busted piston. All wind-up, no follow-through.", isLeftSide = true },
                    new DialogueData.DialogueLine { speakerName = "Dez", dialogueText = "That's the fighter's eye talking. Keep that up and you might actually survive down here.", isLeftSide = false },
                    new DialogueData.DialogueLine { speakerName = "Kade", dialogueText = "I don't want to survive down here, Dez. I want out. Legally out.", isLeftSide = true },
                    new DialogueData.DialogueLine { speakerName = "Dez", dialogueText = "One fight at a time.", isLeftSide = false }
                };
                break;
            case "Scene2_AfterCalder":
                data.sceneTitleText = "After Defeating Calder";
                data.lines = new DialogueData.DialogueLine[]
                {
                    new DialogueData.DialogueLine { speakerName = "Mira", dialogueText = "Kade. I found something in the archive. The maintenance logs for your conduit – they were altered after the incident.", isLeftSide = false },
                    new DialogueData.DialogueLine { speakerName = "Kade", dialogueText = "Altered how?", isLeftSide = true },
                    new DialogueData.DialogueLine { speakerName = "Mira", dialogueText = "Someone scrubbed an entry. A test authorization. I can't pull the original without flagging my own terminal.", isLeftSide = false },
                    new DialogueData.DialogueLine { speakerName = "Kade", dialogueText = "Don't. Not yet. If they catch you–", isLeftSide = true },
                    new DialogueData.DialogueLine { speakerName = "Mira", dialogueText = "I know the risk. I'm not the one taking punches for a living.", isLeftSide = false },
                    new DialogueData.DialogueLine { speakerName = "Dez", dialogueText = "Everything alright?", isLeftSide = false },
                    new DialogueData.DialogueLine { speakerName = "Kade", dialogueText = "No. But keep it moving.", isLeftSide = true }
                };
                break;
            case "Scene3_AfterBrandt":
                data.sceneTitleText = "After Defeating Brandt";
                data.lines = new DialogueData.DialogueLine[]
                {
                    new DialogueData.DialogueLine { speakerName = "Dez", dialogueText = "Brandt's grip has put three fighters in the med bay this year. You walked out standing. People are starting to notice you, Kade. That's not always good news down here.", isLeftSide = false },
                    new DialogueData.DialogueLine { speakerName = "Kade", dialogueText = "Meaning?", isLeftSide = true },
                    new DialogueData.DialogueLine { speakerName = "Dez", dialogueText = "Meaning the higher you climb, the closer you get to the people who run this whole circus. And they don't like surprises.", isLeftSide = false },
                    new DialogueData.DialogueLine { speakerName = "Kade", dialogueText = "Good. I have some questions for them.", isLeftSide = true }
                };
                break;
            case "Scene4_BeforeOsei":
                data.sceneTitleText = "Before Fighting Osei";
                data.lines = new DialogueData.DialogueLine[]
                {
                    new DialogueData.DialogueLine { speakerName = "Kade", dialogueText = "Finn? You're fighting in the Circuit now?", isLeftSide = true },
                    new DialogueData.DialogueLine { speakerName = "Finn Osei", dialogueText = "Debt doesn't care who you used to work next to, Kade.", isLeftSide = false },
                    new DialogueData.DialogueLine { speakerName = "Kade", dialogueText = "We don't have to do this.", isLeftSide = true },
                    new DialogueData.DialogueLine { speakerName = "Finn Osei", dialogueText = "Yeah. We do. But for what it's worth – Lang didn't want to sign that report. Sable's people made it clear what would happen to his pension if he didn't.", isLeftSide = false },
                    new DialogueData.DialogueLine { speakerName = "Kade", dialogueText = "Sable. The Warden herself signed off on this?", isLeftSide = true },
                    new DialogueData.DialogueLine { speakerName = "Finn Osei", dialogueText = "She did more than sign off. Watch yourself, Kade. Whatever's really down in that conduit, she doesn't want it found.", isLeftSide = false }
                };
                break;
            case "Scene5_AfterOsei":
                data.sceneTitleText = "After Defeating Osei";
                data.lines = new DialogueData.DialogueLine[]
                {
                    new DialogueData.DialogueLine { speakerName = "Finn", dialogueText = "You always did hit harder than you looked.", isLeftSide = false },
                    new DialogueData.DialogueLine { speakerName = "Kade", dialogueText = "Sable did this. She's the reason I'm down here at all.", isLeftSide = true },
                    new DialogueData.DialogueLine { speakerName = "Finn", dialogueText = "Then stop climbing the ladder they built for you and go straight for her. Iron Priya's her personal fighter. Beat her, and Sable can't hide behind the Circuit's rules anymore – she'll have to face you herself.", isLeftSide = false },
                    new DialogueData.DialogueLine { speakerName = "Dez", dialogueText = "He's not wrong. But Priya's the real deal. Nobody's beaten her. Ever.", isLeftSide = false },
                    new DialogueData.DialogueLine { speakerName = "Kade", dialogueText = "There's a first time for everything.", isLeftSide = true }
                };
                break;
            case "Scene6_BeforePriya":
                data.sceneTitleText = "Before Fighting Priya";
                data.lines = new DialogueData.DialogueLine[]
                {
                    new DialogueData.DialogueLine { speakerName = "Iron Priya", dialogueText = "The Warden said you'd make it this far. I didn't believe her.", isLeftSide = false },
                    new DialogueData.DialogueLine { speakerName = "Kade", dialogueText = "Believe it.", isLeftSide = true },
                    new DialogueData.DialogueLine { speakerName = "Iron Priya", dialogueText = "She also said you'd stop once you understood what you were really fighting for. Ask yourself – is it your name? Your sister? Or is it just anger, looking for somewhere to land?", isLeftSide = false },
                    new DialogueData.DialogueLine { speakerName = "Kade", dialogueText = "Ask me after.", isLeftSide = true }
                };
                break;
            case "Scene7_BeforeSable":
                data.sceneTitleText = "Before Fighting Sable";
                data.lines = new DialogueData.DialogueLine[]
                {
                    new DialogueData.DialogueLine { speakerName = "Warden Sable", dialogueText = "Congratulations. You're the first worker to reach the Overseer's Ring in four years. The cameras are live, the odds are against you, and every soul in Undercroft is watching. If you win, you walk free – contract cleared, name restored, your sister untouched. Publicly. Officially. No tricks.", isLeftSide = false },
                    new DialogueData.DialogueLine { speakerName = "Kade", dialogueText = "And if I lose?", isLeftSide = true },
                    new DialogueData.DialogueLine { speakerName = "Warden Sable", dialogueText = "Then Undercroft watches its latest hero fall, and the Circuit reminds everyone why they don't fight the system. Either way, I get my show.", isLeftSide = false },
                    new DialogueData.DialogueLine { speakerName = "Kade", dialogueText = "Then let's make it a good one.", isLeftSide = true }
                };
                break;
            case "Scene8_Ending":
                data.sceneTitleText = "Ending";
                data.lines = new DialogueData.DialogueLine[]
                {
                    new DialogueData.DialogueLine { speakerName = "Warden Sable", dialogueText = "You think this changes anything? The Overseer approved the experiment. The Overseer approved the cover-up. I'm just the hand it used.", isLeftSide = false },
                    new DialogueData.DialogueLine { speakerName = "Kade", dialogueText = "Then the hand just got cut off.", isLeftSide = true },
                    new DialogueData.DialogueLine { speakerName = "Mira", dialogueText = "Kade – it's out. I pushed the reactor report to every terminal in the Spire. The original authorization, the scrubbed logs, all of it. It's over.", isLeftSide = false },
                    new DialogueData.DialogueLine { speakerName = "Dez", dialogueText = "Well. I've managed a lot of fighters in my time. Never managed one who took down a Warden.", isLeftSide = false },
                    new DialogueData.DialogueLine { speakerName = "Kade", dialogueText = "I'm not a fighter, Dez. I'm a mechanic. I just fixed what was broken.", isLeftSide = true },
                    new DialogueData.DialogueLine { speakerName = "System", dialogueText = "Warden Sable was removed from her post within the week. Kade and Mira Ferris's contracts were voided. The Overseer issued no statement. The Circuit continues.", isLeftSide = false }
                };
                break;
            default:
                Debug.LogWarning($"Scene ID '{sceneId}' not found.");
                break;
        }

        return data;
    }
}
