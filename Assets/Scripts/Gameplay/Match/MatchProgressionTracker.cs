using System.Collections.Generic;
using QFramework;
using UnityEngine;

namespace EachOneCoin.Gameplay
{
    public sealed class MatchProgressionTracker : MonoBehaviour
    {
        private const float StreakWindowSeconds = 5f;
        private const int StreakTargetCoins = 5;

        [SerializeField] private MatchCoordinator match;

        private readonly Queue<float> recentCoinPickupTimes = new Queue<float>(8);
        private bool reported;
        private int dashHits;
        private int eliminations;
        private bool tookDamage;
        private int coinsCollected;
        private int localSlot = -1;
        private bool achievedFiveCoinsInFiveSeconds;
        private bool subscribed;

        private void Awake()
        {
            if (match == null) match = GetComponent<MatchCoordinator>();
        }

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void Start()
        {
            if (match == null) match = FindObjectOfType<MatchCoordinator>();
            if (match == null || match.IsReplay)
            {
                enabled = false;
                return;
            }
            TrySubscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Update()
        {
            if (reported || match == null) return;
            if (match.IsReplay || match.IsTutorial)
            {
                enabled = false;
                return;
            }

            var model = match.Model;
            if (model == null) return;
            var network = match.IsNetworkMovementTest ? match.NetworkController : null;
            if (match.IsNetworkMovementTest && (network == null || !network.IsRunning || !network.HasMatchState)) return;
            if (localSlot < 0) localSlot = network != null ? network.LocalPlayerSlot : 0;
            if (localSlot < 0 || localSlot >= model.Participants.Count) return;

            var local = model.Participants[localSlot];
            if (network != null)
            {
                if (network.HasCombatState && network.HealthAt(localSlot) < network.MaxHealthAt(localSlot)) tookDamage = true;
                if (network.CurrentMatchStatus == MatchStatus.Finished)
                    ReportOutcome(network.StatusAt(localSlot), network.RemainingTime, network.AuthoritativeDurationSeconds);
            }
            else if (local != null)
            {
                if (local.Health < local.MaxHealth) tookDamage = true;
                if (model.Status == MatchStatus.Finished)
                    ReportOutcome(local.Status, model.RemainingTime, match.InitialDurationSeconds);
            }
        }

        private void TrySubscribe()
        {
            if (subscribed || match == null || match.IsReplay) return;
            subscribed = true;
            match.AttackLanded += HandleAttackLanded;
            match.KnockoutBegan += HandleKnockoutBegan;
            match.ObstacleHit += HandleObstacleHit;
            match.FeedEventRaised += HandleFeedEvent;
        }

        private void Unsubscribe()
        {
            if (!subscribed || match == null) return;
            subscribed = false;
            match.AttackLanded -= HandleAttackLanded;
            match.KnockoutBegan -= HandleKnockoutBegan;
            match.ObstacleHit -= HandleObstacleHit;
            match.FeedEventRaised -= HandleFeedEvent;
        }

        private void HandleAttackLanded(int attacker, int target, float charge)
        {
            if (match == null || match.IsReplay) return;
            if (attacker == ResolveLocalSlot() && target != attacker)
            {
                dashHits++;
            }
        }

        private void HandleKnockoutBegan(int victim, KnockoutReason reason)
        {
            if (match == null || match.IsReplay) return;
            if (victim == ResolveLocalSlot())
            {
                tookDamage = true;
            }
        }

        private int ResolveLocalSlot()
        {
            if (localSlot >= 0) return localSlot;
            if (match == null) return -1;
            if (!match.IsNetworkMovementTest) return 0;
            return match.NetworkController != null ? match.NetworkController.LocalPlayerSlot : -1;
        }

        private void HandleObstacleHit(int victim)
        {
            if (victim == ResolveLocalSlot()) tookDamage = true;
        }

        private void HandleFeedEvent(MatchFeedEvent evt)
        {
            if (reported || match == null || match.IsReplay) return;
            int slot = ResolveLocalSlot();
            if (evt.Type == MatchFeedEventType.PlayerKnockedDown && evt.SecondarySlot == slot && evt.PrimarySlot != slot && slot >= 0)
                eliminations++;
            if (evt.Type != MatchFeedEventType.CoinCollected || evt.PrimarySlot != slot || evt.Value <= 0 || slot < 0) return;
            coinsCollected += evt.Value;
            float now = Time.time;
            for (int i = 0; i < evt.Value; i++) recentCoinPickupTimes.Enqueue(now);
            while (recentCoinPickupTimes.Count > 0 && now - recentCoinPickupTimes.Peek() > StreakWindowSeconds) recentCoinPickupTimes.Dequeue();
            if (recentCoinPickupTimes.Count >= StreakTargetCoins) achievedFiveCoinsInFiveSeconds = true;
        }

        internal void ReportSinglePlayerOutcomeBeforeExit()
        {
            if (reported || match == null || match.IsReplay || match.IsTutorial || match.IsNetworkMovementTest) return;
            var model = match.Model;
            if (model == null || model.Status != MatchStatus.Playing || model.Participants.Count == 0) return;
            var status = model.Participants[0].Status;
            if (status != ParticipantStatus.Won && status != ParticipantStatus.Lost) return;
            ReportOutcome(status, model.RemainingTime, match.InitialDurationSeconds);
        }

        private void ReportOutcome(ParticipantStatus status, float remaining, float duration)
        {
            reported = true;
            var progression = GameArchitecture.Interface.GetSystem<ProgressionSystem>();
            if (progression == null) return;

            float elapsed = Mathf.Max(0f, duration - remaining);
            bool won = status == ParticipantStatus.Won;

            ProjectProgression.RecordMatch(progression, new MatchOutcomeRecord
            {
                IsReplay = match.IsReplay,
                IsLan = match.IsNetworkMovementTest,
                Won = won,
                CoinsCollected = coinsCollected,
                CoinsStolen = 0,
                DashHits = dashHits,
                Eliminations = eliminations,
                Flawless = won && !tookDamage,
                Comeback = won && tookDamage,
                AchievedFiveCoinsInFiveSeconds = achievedFiveCoinsInFiveSeconds,
                SurvivedSeconds = Mathf.RoundToInt(elapsed),
                MapId = match.MapDefinition != null ? match.MapDefinition.MapId : string.Empty
            });
        }
    }
}
