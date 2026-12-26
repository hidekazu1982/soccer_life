using System;

namespace SoccerClub.Core
{
    [Serializable]
    public sealed class GameSaveFile
    {
        public const int CurrentVersion = 1;

        public int Version;
        public string RandomState;
        public long DateTicks;
        public bool GameOver;
        public int LeagueLevel;
        public int DroughtSeasons;
        public int TitleStreak;
        public string PlayerClubId;
        public ClubSave[] Clubs;
        public StaffSave[] FrontMarket;
        public FixtureSave[] LeagueFixtures;
        public FixtureSave[] CupFixtures;
        public CupTieSave[] CupTies;
        public bool HasRound2Seeds;
        public string[] Round2SeedIds;
        public long Round2DateTicks;
        public string[] Round1WinnerIds;
        public LaterRoundSave[] LaterRounds;
        public PendingCupTieSave[] PendingCupTies;
        public MonthLedgerSave MonthLedger;
        public MonthLedgerSave PendingMonthReport;
        public SponsorOfferSave PendingSponsor;
        public SponsorCutSave PendingSponsorCut;
        public string PersonnelWindowKey;
        public long WindowStartTicks;
        public long WindowEndTicks;
        public string BudgetWindowKey;
        public string AnnouncedWinterKey;
        public int GreetedYear;
        public string TicketKey;
        public string CampKey;
        public string RenewalKey;

        /// <summary>契約満了の会議室をまだ見せていない選手。</summary>
        public PlayerSave[] ExpiryQueue;

        /// <summary>最後に出した季節のイベント（年:id）。</summary>
        public string SeasonalKey;
        public WindowDealSave[] Deals;
        public ClubStorySave Story;
        public PlayerSave[] FreeAgents;
        public int FreeAgentSerial;
        public int StaffOfferMonth;
        public int StaffOfferDay;
        public int StaffOfferRole;
        public int StaffOfferLevel;
        public string StaffOfferName;
        public bool StaffOfferDone;
        // サポートキャラ。今日対応済みの日付と、キャンセルで出さない内容（期限つき）。
        public long SupportDoneTicks;
        /// <summary>施設のレベルアップを最後に提案した日。0 は未提案。</summary>
        public long SupportFacilityTicks;
        /// <summary>フロント人事を最後に提案した日。0 は未提案。</summary>
        public long SupportFrontTicks;
        /// <summary>選ぶまで出し続けている提案のキー。なければ null（古いセーブも null）。</summary>
        public string SupportPendingKey;
        /// <summary>出し続けている提案を最初に出した日。0 はロードした日から数える（古いセーブ）。</summary>
        public long SupportPendingTicks;
        public string[] SupportSnoozeKeys;
        public long[] SupportSnoozeUntil;
        // 版 1.82：コーチの特訓の提案（コーチの id と出した日）と、目覚めてまだ見せていない選手。
        public string TrainingCoachId;
        public long TrainingShownTicks;
        public string[] AwakenedPlayerIds;
        // 選手同士の関係（友達・恋人・夫婦）。古いセーブでは null。
        public RelationshipSave[] Relationships;

        /// <summary>続きものの劇の「注目の組」。古いセーブでは null（組なしで始まる）。</summary>
        public StorySlotSave[] FeaturedStories;
        /// <summary>最後に関係イベント（友達・恋人・夫婦・親友）が起きた日。0 は未発生。名前は互換のため据え置き。</summary>
        public long LastFriendEventTicks;

        /// <summary>頭上に吹き出しアイコンを出して待っている関係イベント。A が空なら無し。</summary>
        public string RelationBubbleA;
        public string RelationBubbleB;
        public int RelationBubbleNext;
        public long RelationBubbleTicks;

        /// <summary>居残り練習を抽選した週（月曜）。0 は未抽選。</summary>
        public long ExtraPracticeWeekTicks;

        /// <summary>その週に居残り練習をする日。0 はその週は無し。</summary>
        public long ExtraPracticeDayTicks;

        /// <summary>T-083：居残り練習の続きもの・単体の順番カウンタ。</summary>
        public int ExtraPracticeTurn;

        /// <summary>T-083：練習中の組（A・B の id、種類、終わった回数）。A が空なら無し。</summary>
        public string ExtraPracticeSeriesA;
        public string ExtraPracticeSeriesB;
        public int ExtraPracticeSeriesStat;
        public int ExtraPracticeSeriesCount;

        /// <summary>T-083：居残り練習で覚えて、まだ画面で見せていない選手とスキル（同じ順）。</summary>
        public string[] LearnedSkillPlayerIds;
        public string[] LearnedSkillIds;

        /// <summary>最後に開いたパーティ（年:id）。</summary>
        public string PartyKey;

        /// <summary>パーティに招待されて移籍しにくくなっている選手（id・期限・割合は同じ順）。</summary>
        public string[] PartyLoyalIds;
        public long[] PartyLoyalUntil;
        public int[] PartyLoyalPercent;
    }

    [Serializable]
    public sealed class RelationshipSave
    {
        public string PlayerIdA;
        public string PlayerIdB;
        public int Stage;
        public int Affinity;
        public long SinceTicks;
    }

    [Serializable]
    public sealed class StorySlotSave
    {
        public string PlayerIdA;
        public string PlayerIdB;
        public int Target;
        public string StoryId;
        public int NextEpisode;
        public long LastViewedTicks;
        public string[] Memories;
    }

    [Serializable]
    public sealed class WindowDealSave
    {
        public long DateTicks;
        public bool Incoming;
        public string PlayerId;
        public PlayerSave Player;
    }

    [Serializable]
    public sealed class ClubStorySave
    {
        public int Kind;
        public int Step;
        public int StepCount;
        public int ApplyStep;
        public bool Applied;
        public bool Budget;
        public int BudgetPercent;
        public bool Leaves;
        public bool Signs;
        public bool Negotiates;
        public string WindowKey;
        public string PlayerId;
        public string Fee;
        public string Retain;
        public string Salary;
        public string Title0;
        public string Title1;
        public string Title2;
        public string Title3;
        public string Page0;
        public string Page1;
        public string Page2;
        public string Page3;
        public PlayerSave Incoming;

        /// <summary>パーティに招待する選手。</summary>
        public string[] Invited;

        // 版 1.98：移籍・補強の交渉。HasNegotiation が false なら古いセーブ。
        public bool HasNegotiation;
        public double Chance;
        public double BaseChance;
        public double Roll;
        public int Round;
        public bool NegotiationDone;
        public bool Forced;
        public int RaisePercent;
        public bool PlayPromise;
        public string[] Chosen;
    }

    [Serializable]
    public sealed class MonthLedgerSave
    {
        public int Year;
        public int Month;
        public string Sponsor;
        public string Goods;
        public string Gate;
        public string Broadcast;
        public string Prize;
        public string Other;
        public string Operating;
        public string Advertising;
        public string Development;
        public string Facilities;
        public string FrontWages;
        public string SquadWages;
        public string Reinforcement;
        public string Coins;
    }

    [Serializable]
    public sealed class ClubSave
    {
        public string Id;
        public string Name;
        public int EmblemIndex;
        public bool NumberTextIsWhite;
        public string Coins;
        public string Reinforcement;
        public string Advertising;
        public int TicketPrice;
        public string Operating;
        public int CoreSupporters;
        public int LightSupporters;
        public bool DevelopmentPaid;
        public int MatchesSinceWindow;
        public int PreviousLeagueRank;
        public int LeaguePoints;
        public int GoalsFor;
        public int GoalsAgainst;
        public int Wins;
        public int Draws;
        public int Losses;
        public int LosingStreak;
        public int UnpaidMonths;
        public SponsorSave[] Sponsors;
        public PlayerSave[] Squad;
        public PlayerSave[] Academy;
        public StaffSave Secretary;
        public StaffSave GeneralManager;
        public StaffSave[] Strengthening;
        public StaffSave[] Sales;
        public StaffSave[] PublicRelations;
        public StaffSave[] Business;
        public StaffSave[] AcademyStaff;
        public StaffSave Manager;
        public StaffSave HeadCoach;
        public StaffSave[] Coaches;
        public StaffSave PhysicalCoach;
        public StaffSave[] Trainers;
        public StaffSave Doctor;
        public FacilitySave Stadium;
        public FacilitySave Transport;
        public FacilitySave TrainingGround;
        public FacilitySave TrainingFacility;
        public FacilitySave Clubhouse;
    }

    [Serializable]
    public sealed class SponsorSave
    {
        public string Name;
        public string Monthly;
        public int MonthsLeft;
        public int CutRank;
        public int CutLosses;
    }

    [Serializable]
    public sealed class SponsorCutLineSave
    {
        public string Name;
        public int CutRank;
        public int CutLosses;
    }

    [Serializable]
    public sealed class SponsorCutSave
    {
        public SponsorCutLineSave[] Lines;
    }

    [Serializable]
    public sealed class SponsorOfferSave
    {
        public string SponsorName;
        public string StaffName;
        public string Monthly;
        public string Upfront;
        public int Months;
        public int ActiveContracts;
        public int CutRank;
        public int CutLosses;
        public long OfferedTicks;
    }

    [Serializable]
    public sealed class PlayerSave
    {
        public string Id;
        public string Name;
        public int Age;
        public int Phase;
        public int Rarity;
        public int Style;
        public int PreferredPosition;
        public string Offense;
        /// <summary>版 1.71。空なら古いセーブで、Offense をタイプの配分で分ける。</summary>
        public string Shoot;
        public string Dribble;
        public string Pass;
        /// <summary>版 1.71。PlayerType の数値。0 は未設定。</summary>
        public int Type;
        public string Defense;
        public string StaminaMax;
        public string StaminaCurrent;
        public int Condition;
        public int InjuryDays;
        public int Appearances;
        public int SeasonGoals;
        public int SeasonAssists;
        public int SeasonSaves;
        public string SeasonRatingSum;
        public int SeasonRatedMatches;
        public long LastPlayedTicks;
        public long LastGoalTicks;
        public bool Married;
        public int Children;
        public int[] Suitabilities;
        public string ContractSalary;
        // 0 = 未設定（古いセーブ。id から決める）、1 = 男性、2 = 女性。
        public int Gender;
        // 背番号。0 = 未設定（古いセーブ。クラブハウスを開いたときに付ける）。
        public int ShirtNumber;
        // 版 1.82：スキル 3 枠（空なら古いセーブで、潜在スキルを id から決める）・潜在スキルが目覚めたか・特訓の残り営業日とコーチ。
        public string[] Skills;
        public bool LatentRevealed;
        public int TrainingDays;
        public string TrainingCoachId;
        // 版 1.98：出場機会の約束（0 なし、1 約束中、2 守れなかった・不満の知らせ待ち）と、約束からの試合数・出場数・休んだ数。
        public int PromiseState;
        public int PromiseMatches;
        public int PromisePlayed;
        public int PromiseExcused;
        // 版 1.86：顔のパーツ。FaceHead 0 は古いセーブで、今までの顔のまま。
        public int FaceHead;
        public int FaceEyes;
        public int FaceBrows;
        public int FaceMouth;
    }

    [Serializable]
    public sealed class StaffSave
    {
        public bool Has;
        public string Id;
        public string Name;
        public int Age;
        public int Level;
        public bool IsFrontOffice;
        public int FrontRole;
        public int TeamRole;
        public int Policy;
        public int FavoriteFormation;
        public int FavoriteStyle;
        public int LineupPriority;
        public int ScoutedGroup;
        public bool Married;
        public int Children;
        public long JoinedTicks;
        /// <summary>0 は古いセーブ（id から決め直す）、1 は男、2 は女。</summary>
        public int Gender;
    }

    [Serializable]
    public sealed class FacilitySave
    {
        public int Level;
        public string BaseCost;
    }

    [Serializable]
    public sealed class FixtureSave
    {
        public string Id;
        public long DateTicks;
        public string HomeId;
        public string AwayId;
        public bool IsLeague;
        public bool IsCup;
        public int CupRound;
        public int Leg;
        public bool HasResult;
        public int HomeGoals;
        public int AwayGoals;
        public bool DecidedByPenalty;
        // PK 戦の成功数。古いセーブは 0-0（得点に 1 足してある）。
        public int HomePk;
        public int AwayPk;
        public bool ConsequencesApplied;
        public string GateIncome;
        public string AdvertisingSpent;
        public string OperatingPaid;
        public string OperatingRequired;
        public string HomeAppearancePaid;
        public string HomeWinPaid;
        public string AwayAppearancePaid;
        public string AwayWinPaid;
        public int Attendance;
        public int StadiumCapacity;
    }

    [Serializable]
    public sealed class CupTieSave
    {
        public string Id;
        public string FirstHomeId;
        public string FirstAwayId;
        public int FirstHomeGoals;
        public int FirstAwayGoals;
        public int SecondHomeGoals;
        public int SecondAwayGoals;
        public bool Complete;
    }

    [Serializable]
    public sealed class LaterRoundSave
    {
        public int Round;
        public string[] ClubIds;
    }

    [Serializable]
    public sealed class PendingCupTieSave
    {
        public string TieId;
        public int Round;
        public long FirstLegTicks;
        public string HomeId;
        public string HomeFeeder;
        public string AwayId;
        public string AwayFeeder;
    }
}
