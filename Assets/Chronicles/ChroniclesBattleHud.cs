using UnityEngine;

namespace MythicChronicles
{
    // Controls laid over a running battle, drawn by Unity's own GUI on top of the battle camera.
    public sealed partial class ChroniclesGame
    {
        private GUIStyle hudText, hudButton, hudBar;

        private void BattleHud(float scale)
        {
            if (battle == null) return;
            if (battle.LiveArena)
            {
                if (battle.DrawArenaControls()) EndLivePractice("Practice ended");
                return;
            }
            if (battle.PanelLayout)
            {
                if (battle.DrawComicControls()) LeaveBattle();
                return;
            }
            if (hudText == null)
            {
                hudText = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true, alignment = TextAnchor.MiddleCenter };
                hudText.normal.textColor = new Color(1f, .93f, .72f);
                hudBar = new GUIStyle(GUI.skin.box) { border = new RectOffset(0, 0, 0, 0) };
                hudBar.normal.background = OrnateGuiSkin.Art("bar_plate");
                hudButton = new GUIStyle(GUI.skin.button) { fontSize = 15, fontStyle = FontStyle.Bold };
            }
            battle.DrawWorldLabels(scale);
            GUI.Box(new Rect(12, 22, 516, 106), GUIContent.none, hudBar);
            GUI.Label(new Rect(20, 29, 500, 45),
                inArenaTraining ? "ARENA TRAINING • NPC OPPONENT" :
                inLabyrinth ? "WEEKLY LABYRINTH • ROOM " + progress.LabyrinthState().nextRoom :
                inRaid ? "DAILY WORLD BOSS" :
                inGuildBoss ? "GUILD BOSS • DAILY ASSAULT" :
                inTournament ? "TOURNAMENT • " + ChroniclesTournament.RoundNames[Mathf.Min(progress.Data.tournamentRoundsWon, ChroniclesTournament.Rounds - 1)] :
                inEventAdventure ? "EVENT ADVENTURE • STAGE " + selectedAdventureStage :
                inElementalGate ? ChroniclesElementalGates.GateName(selectedGateElement).ToUpperInvariant() + " • LEVEL " + progress.GateState(selectedGateElement).unlockedLevel :
                inTower ? ChroniclesTowers.DisplayName(selectedTowerOrigin) + " • FLOOR " + selectedTowerFloor :
                activeTrialMode.ToString().ToUpperInvariant() + " • " + WorldsCatalog.GetStage(stageId).name, hudText);
            GUI.Label(new Rect(29, 73, 460, 36), "ROUND " + battle.RoundNumber + " / " + ChroniclesTurnSetups.MaxRounds +
                (inRaid ? "   •   BOSS DAMAGE " + battle.RaidDamageScore : ""), hudText);
            if (GUI.Button(new Rect(20, 837, 153, 65), battle.Paused ? "RESUME" : "PAUSE", hudButton)) battle.Paused = !battle.Paused;
            if (GUI.Button(new Rect(184, 837, 159, 65), "SPEED x" + battle.Speed, hudButton)) battle.Speed = battle.Speed >= 2f ? 1f : 2f;
            if (GUI.Button(new Rect(354, 837, 160, 65), "RETREAT", hudButton)) LeaveBattle();
        }

        private void LeaveBattle()
        {
            CleanupBattle();
            page = Page.Formation;
        }
    }
}
