using System.Collections.Generic;
using System.Globalization;
using SoccerClub.Core;
using SoccerClub.Data;
using UnityEngine;

namespace SoccerClub.UI
{
    public enum TrainingChoice
    {
        None,
        Accept,
        Decline
    }

    /// <summary>
    /// 版 1.82：コーチの特訓（Figma main_training_proposal）と、潜在スキルの目覚め（main_skill_awaken）。
    /// どちらも ADV の形（左に立ち絵、下にメッセージ枠）。座標は 1920x1080 の基準。
    /// </summary>
    public sealed class SkillTrainingView
    {
        // support_event と同じ立ち絵とメッセージ枠。
        static readonly Rect CharacterRect = new Rect(29f, 27f, 965f, 1188f);
        static readonly Rect MessageBox = new Rect(112f, 848f, 800f, 200f);
        static readonly Rect MessageText = new Rect(152f, 896f, 720f, 120f);
        static readonly Rect SpeakerPlate = new Rect(391f, 818f, 400f, 60f);
        static readonly Rect SpeakerText = new Rect(441f, 818f, 300f, 60f);
        static readonly Rect DepartmentPlate = new Rect(233f, 818f, 200f, 60f);
        static readonly Rect DepartmentText = new Rect(243f, 818f, 180f, 60f);
        static readonly Rect FavoritePill = new Rect(601f, 760f, 190f, 46f);
        static readonly Color SpeakerPlateColor = new Color(0xD1 / 255f, 0xD1 / 255f, 0xD6 / 255f, 1f);

        // 特訓の提案（右のパネル）。
        static readonly Rect Panel = new Rect(940f, 150f, 940f, 810f);
        static readonly Rect TitlePlank = new Rect(1210f, 112f, 400f, 76f);
        static readonly Rect Header = new Rect(970f, 222f, 880f, 52f);
        static readonly Rect ListArea = new Rect(970f, 286f, 880f, 434f);
        const float RowHeight = 96f;
        const float RowStride = 106f;
        static readonly Rect NoteRect = new Rect(970f, 728f, 880f, 36f);
        static readonly Rect AcceptButton = new Rect(985f, 846f, 400f, 80f);
        static readonly Rect DeclineButton = new Rect(1435f, 846f, 400f, 80f);
        const float ColName = 120f;
        const float ColAge = 470f;
        const float ColOverall = 560f;
        const float ColPeriod = 700f;

        // 目覚め（右の看板とカード）。
        static readonly Rect Banner = new Rect(1060f, 220f, 640f, 104f);
        static readonly Rect Card = new Rect(1000f, 400f, 760f, 200f);
        static readonly Rect Glow = new Rect(-70f, -80f, 1000f, 1000f);

        static readonly Color Cream = Hex(0xFFF8E7);
        static readonly Color DarkBrown = Hex(0x4A2E14);
        static readonly Color Brown = Hex(0x8B5A2B);
        static readonly Color HeadBrown = Hex(0x6B4423);
        static readonly Color RowFill = Hex(0xFFFDF6);
        static readonly Color RowLine = Hex(0xE2CFA5);
        static readonly Color Yellow = Hex(0xF5C542);
        static readonly Color Gold = Hex(0xC98B1E);
        static readonly Color PillFavorite = Hex(0xF2B233);
        static readonly Color PillOther = Hex(0xEFE3C8);
        static readonly Color FavoriteGreen = Hex(0x5BAA45);
        static readonly Color Text = Hex(0x3B2A1A);

        readonly AvatarLibrary _avatars = new AvatarLibrary();
        bool _libraryLoaded;
        Texture2D _background;
        Texture2D _stand;
        string _standKey;
        Texture2D _glow;

        string _selectedId;
        float _scroll;
        bool _press;
        bool _moved;
        Vector2 _pressPos;
        float _lastY;
        float _awakeStart = -1f;
        string _awakeId;

        GUIStyle _label;
        GUIStyle _title;
        GUIStyle _plate;
        GUIStyle _speaker;
        GUIStyle _message;
        GUIStyle _cell;
        GUIStyle _cellLeft;
        GUIStyle _head;
        GUIStyle _button;
        GUIStyle _hit;
        Font _font;

        /// <summary>特訓の提案。Accept のときは picked に選んだ選手が入る。</summary>
        public TrainingChoice DrawProposal(GameSession session, TrainingProposal proposal, Font font, out Player picked)
        {
            picked = null;
            if (session == null || proposal == null) return TrainingChoice.None;
            EnsureStyles(font);
            var club = session.PlayerClub;
            var coach = session.TrainingCoach(proposal);
            var candidates = session.TrainingCandidates(proposal);
            if (coach == null || candidates.Count == 0) return TrainingChoice.Decline;
            if (FindCandidate(candidates, _selectedId) == null) _selectedId = candidates[0].Player.Id;

            DrawBackground(0.5f);
            EnsureStand(coach.Id, club, coach, null);
            if (_stand != null)
            {
                var rect = AvatarPhotos.Enabled ? AvatarPhotos.TalkStandRect(CharacterRect) : CharacterRect;
                GUI.DrawTexture(TalkMotion.Apply(AvatarPhotos.StandArea(rect, _stand), true), AvatarLibrary.Face(_stand, true), ScaleMode.StretchToFill, true);
            }

            var group = SkillCatalog.TrainingGroup(coach);
            string groupLabel = GroupLabel(group);
            DrawMessage(RoleLabel(coach), coach.Name,
                "潜在能力を引き出す特訓をさせてください！\n得意の" + groupLabel + "なら早く仕上がりますよ。");
            Fill(FavoritePill, FavoriteGreen, FavoritePill.height * 0.5f);
            Outline(FavoritePill, Color.white, 3f, FavoritePill.height * 0.5f);
            Label(FavoritePill, "得意：" + groupLabel, _plate, Color.white, 26);

            // パネル
            Fill(Panel, Cream, 36f);
            Outline(Panel, DarkBrown, 6f, 36f);
            Fill(TitlePlank, Brown, TitlePlank.height * 0.5f);
            Outline(TitlePlank, DarkBrown, 4f, TitlePlank.height * 0.5f);
            Label(TitlePlank, "特訓の提案", _title, Color.white, 38);

            Fill(Header, HeadBrown, 12f);
            Label(new Rect(Header.x, Header.y, 100f, Header.height), "POS", _head, Color.white, 22);
            Label(new Rect(Header.x + ColName, Header.y, 330f, Header.height), "名前", _head, Color.white, 22);
            Label(new Rect(Header.x + ColAge, Header.y, 80f, Header.height), "AGE", _head, Color.white, 22);
            Label(new Rect(Header.x + ColOverall, Header.y, 120f, Header.height), "総合力", _head, Color.white, 22);
            Label(new Rect(Header.x + ColPeriod, Header.y, 150f, Header.height), "期間", _head, Color.white, 22);

            float content = candidates.Count * RowStride - (RowStride - RowHeight);
            float maxScroll = Mathf.Max(0f, content - ListArea.height);
            int tapped = UpdateScroll(maxScroll, candidates.Count);
            if (tapped >= 0) _selectedId = candidates[tapped].Player.Id;

            GUI.BeginGroup(ListArea);
            float y = -_scroll;
            for (int i = 0; i < candidates.Count; i++, y += RowStride)
            {
                if (y + RowHeight < 0f || y > ListArea.height) continue;
                DrawRow(candidates[i], y, candidates[i].Player.Id == _selectedId);
            }

            GUI.EndGroup();
            if (maxScroll > 0.5f)
            {
                var track = new Rect(ListArea.xMax + 6f, ListArea.y, 10f, ListArea.height);
                Fill(track, RowLine, 5f);
                float thumb = Mathf.Clamp(track.height * ListArea.height / content, 32f, track.height);
                float span = Mathf.Max(1f, track.height - thumb);
                Fill(new Rect(track.x, track.y + span * (_scroll / maxScroll), track.width, thumb), Brown, 5f);
            }

            Label(NoteRect, "★＝コーチの得意ポジション（早く終わる）　期間は営業日（日曜とウィンターブレイクは進まない）", _cellLeft, Brown, 20);

            var choice = TrainingChoice.None;
            if (DrawButton(AcceptButton, "この選手で特訓する", PillFavorite))
            {
                var pick = FindCandidate(candidates, _selectedId);
                if (pick != null)
                {
                    picked = pick.Player;
                    choice = TrainingChoice.Accept;
                }
            }

            if (DrawButton(DeclineButton, "今回は見送る", Cream)) choice = TrainingChoice.Decline;
            return choice;
        }

        void DrawRow(TrainingCandidate candidate, float y, bool selected)
        {
            var player = candidate.Player;
            var row = new Rect(0f, y, ListArea.width, RowHeight);
            var position = player.BestPosition();
            var group = PositionUtility.GroupOf(position);
            var groupColor = PositionUtility.GroupColor(group);
            Fill(row, selected ? Color.white : Color.Lerp(RowFill, groupColor, 0.14f), 16f);
            Fill(new Rect(0f, y, 100f, RowHeight), groupColor, new Vector4(16f, 0f, 0f, 16f));
            Outline(row, selected ? Yellow : RowLine, selected ? 4f : 2f, 16f);
            var posText = group == PositionGroup.MF ? Text : Color.white;
            if (group == PositionGroup.GK)
            {
                Label(new Rect(0f, y, 100f, RowHeight), "GK", _title, posText, 30);
            }
            else
            {
                Label(new Rect(0f, y + 14f, 100f, 40f), GroupLabel(group), _title, posText, 30);
                Label(new Rect(0f, y + 54f, 100f, 30f), position.ToString(), _title, posText, 22);
            }

            Label(new Rect(ColName, y, 330f, RowHeight), player.Name ?? "", _cellLeft, Text, 26);
            Label(new Rect(ColAge, y, 80f, RowHeight), player.Age.ToString(CultureInfo.InvariantCulture), _cell, Text, 24);
            Label(new Rect(ColOverall, y, 120f, RowHeight), player.DisplayOverall.ToString(CultureInfo.InvariantCulture), _cell, Text, 24);
            var pill = new Rect(ColPeriod, y + 24f, 150f, 48f);
            Fill(pill, candidate.Favorite ? PillFavorite : PillOther, 24f);
            Outline(pill, Brown, 2f, 24f);
            string days = candidate.Days.ToString(CultureInfo.InvariantCulture) + "日";
            Label(pill, candidate.Favorite ? "★ " + days : days, _cell, DarkBrown, 24);
        }

        /// <summary>潜在スキルの目覚め。どこかをタップしたら true（閉じる）。</summary>
        public bool DrawAwakening(GameSession session, Player player, Font font)
        {
            if (session == null || player == null) return true;
            var skill = SkillCatalog.Latent(player);
            if (skill == null) return true;
            return DrawSkillGain(session, player, skill, font,
                "潜在スキルが目覚めた！", "潜在スキル",
                SkillCatalog.LatentMultiplier, "（潜在スキルは通常の1.5倍で効く）",
                AwakeLine(player), player.Id);
        }

        /// <summary>居残り練習で覚えたスキル。どこかをタップしたら true（閉じる）。</summary>
        public bool DrawLearnedSkill(GameSession session, Player player, SkillDef skill, Font font)
        {
            if (session == null || player == null || skill == null) return true;
            return DrawSkillGain(session, player, skill, font,
                "スキルを覚えた！", "スキル習得",
                1d, skill.Text ?? "",
                LearnedLine(player, skill), (player.Id ?? "") + "|" + (skill.Id ?? ""));
        }

        bool DrawSkillGain(GameSession session, Player player, SkillDef skill, Font font,
            string bannerTitle, string tagLabel, double scale, string subNote, string speech, string animKey)
        {
            EnsureStyles(font);
            var club = session.PlayerClub;
            if (_awakeId != animKey)
            {
                _awakeId = animKey;
                _awakeStart = UnityEngine.Time.unscaledTime;
            }

            float t = UnityEngine.Time.unscaledTime - _awakeStart;
            float appear = Mathf.Clamp01(t / 0.5f);

            DrawBackground(0.6f);
            EnsureGlow();
            float pulse = 0.85f + 0.15f * Mathf.Sin(t * 2.4f);
            var previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, appear * pulse);
            if (_glow != null) GUI.DrawTexture(Glow, _glow, ScaleMode.StretchToFill, true);
            GUI.color = previous;

            EnsureStand(player.Id, club, null, player);
            if (_stand != null)
            {
                var rect = AvatarPhotos.Enabled ? AvatarPhotos.TalkStandRect(CharacterRect) : CharacterRect;
                GUI.DrawTexture(TalkMotion.Apply(AvatarPhotos.StandArea(rect, _stand), true), AvatarLibrary.Face(_stand, true), ScaleMode.StretchToFill, true);
            }

            var group = PositionUtility.GroupOf(player.BestPosition());
            DrawMessage(GroupLabel(group), player.Name, speech);
            // タップで進む印（点滅）。
            if (Mathf.Repeat(t, 1f) < 0.65f)
                Label(new Rect(MessageBox.xMax - 52f, MessageBox.yMax - 46f, 36f, 36f), "▼", _title, Gold, 28);

            GUI.color = new Color(1f, 1f, 1f, appear);
            float drop = (1f - appear) * 30f;
            var banner = new Rect(Banner.x, Banner.y - drop, Banner.width, Banner.height);
            Fill(banner, Brown, banner.height * 0.5f);
            Outline(banner, DarkBrown, 5f, banner.height * 0.5f);
            Label(banner, bannerTitle, _title, Color.white, 46);

            var card = new Rect(Card.x, Card.y + drop, Card.width, Card.height);
            Fill(card, Cream, 24f);
            Outline(card, Gold, 6f, 24f);
            var tag = new Rect(card.x + 30f, card.y + 30f, 190f, 48f);
            Fill(tag, Gold, 24f);
            Label(tag, tagLabel, _plate, Color.white, 24);
            Label(new Rect(card.x + 240f, card.y + 18f, card.width - 270f, 72f), skill.Name, _cellLeft, DarkBrown, 52);
            Label(new Rect(card.x + 30f, card.y + 100f, card.width - 60f, 50f),
                SkillCatalog.EffectText(skill, scale), _cellLeft, DarkBrown, 32);
            Label(new Rect(card.x + 30f, card.y + 148f, card.width - 60f, 34f),
                subNote, _cellLeft, Brown, 22);

            // きらきら
            DrawSparkle(new Vector2(1010f, 250f), 40f, t, 0f);
            DrawSparkle(new Vector2(1770f, 260f), 30f, t, 1.3f);
            DrawSparkle(new Vector2(1800f, 620f), 44f, t, 2.1f);
            DrawSparkle(new Vector2(990f, 650f), 28f, t, 0.7f);
            GUI.color = previous;

            // 出てすぐの誤タップを防ぐ。
            if (t < 0.6f) return false;
            return GUI.Button(new Rect(-200f, -200f, GameRunner.ReferenceWidth + 400f, GameRunner.ReferenceHeight + 400f), GUIContent.none, _hit);
        }

        void DrawSparkle(Vector2 center, float size, float t, float phase)
        {
            float a = 0.4f + 0.6f * Mathf.Abs(Mathf.Sin(t * 2f + phase));
            var previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, previous.a * a);
            Label(new Rect(center.x - size, center.y - size, size * 2f, size * 2f), "★", _title, Hex(0xFFE08A), Mathf.RoundToInt(size * 1.4f));
            GUI.color = previous;
        }

        static readonly string[] AwakeLines =
        {
            "なんだか体が軽い…！\n今ならいける気がします！",
            "これが、自分の中に眠っていた力…！\n早く試合で試したいです！",
            "特訓のおかげで、何かが目を覚ましました。\nコーチ、ありがとうございます！"
        };

        static readonly string[] LearnedLines =
        {
            "続けてきてよかった！\n体にしっかり染み込んだ気がします！",
            "居残り練習の成果が出ました！\n次の試合で試してみます！",
            "2人で積み重ねてきたおかげです！\n新しい武器が手に入りました！"
        };

        static string AwakeLine(Player player)
        {
            int hash = 17;
            string id = player.Id ?? "";
            for (int i = 0; i < id.Length; i++) hash = unchecked(hash * 31 + id[i]);
            return AwakeLines[(hash & int.MaxValue) % AwakeLines.Length];
        }

        static string LearnedLine(Player player, SkillDef skill)
        {
            int hash = 23;
            string key = (player.Id ?? "") + "|" + (skill.Id ?? "");
            for (int i = 0; i < key.Length; i++) hash = unchecked(hash * 31 + key[i]);
            return LearnedLines[(hash & int.MaxValue) % LearnedLines.Length];
        }

        /// <summary>画面を閉じたら立ち絵を捨てる。</summary>
        public void Clear()
        {
            _standKey = null;
            if (_stand != null)
            {
                Object.Destroy(_stand);
                _stand = null;
            }

            _selectedId = null;
            _scroll = 0f;
            _press = false;
            _awakeId = null;
        }

        void DrawMessage(string department, string speaker, string text)
        {
            Fill(MessageBox, new Color(1f, 1f, 1f, 0.9f), 10f);
            Label(MessageText, text, _message, Color.black, 32);
            Fill(SpeakerPlate, SpeakerPlateColor, SpeakerPlate.height * 0.5f);
            Label(SpeakerText, string.IsNullOrEmpty(speaker) ? "スタッフ" : speaker, _speaker, Color.black, 32);
            Fill(DepartmentPlate, Color.black, DepartmentPlate.height * 0.5f);
            Label(DepartmentText, department, _plate, Color.white, 30);
        }

        static string RoleLabel(StaffMember staff)
        {
            return staff != null && staff.TeamRole == TeamStaffRole.HeadCoach ? "ヘッドコーチ" : "コーチ";
        }

        static string GroupLabel(PositionGroup group)
        {
            switch (group)
            {
                case PositionGroup.GK: return "GK";
                case PositionGroup.DF: return "DF";
                case PositionGroup.MF: return "MF";
                default: return "FW";
            }
        }

        static TrainingCandidate FindCandidate(List<TrainingCandidate> list, string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < list.Count; i++)
                if (list[i].Player.Id == id) return list[i];
            return null;
        }

        /// <summary>一覧のスクロール。ドラッグしないで離したら、その行の番号を返す（なければ -1）。</summary>
        int UpdateScroll(float maxScroll, int count)
        {
            _scroll = Mathf.Clamp(_scroll, 0f, maxScroll);
            var e = Event.current;
            if (e == null) return -1;
            bool over = ListArea.Contains(e.mousePosition);
            if (e.type == EventType.ScrollWheel && over && maxScroll > 0.5f)
            {
                _scroll = Mathf.Clamp(_scroll + e.delta.y * 24f, 0f, maxScroll);
                e.Use();
            }
            else if (e.type == EventType.MouseDown && e.button == 0 && over)
            {
                _press = true;
                _moved = false;
                _pressPos = e.mousePosition;
                _lastY = e.mousePosition.y;
                e.Use();
            }
            else if (_press && e.type == EventType.MouseDrag)
            {
                if (!_moved && Mathf.Abs(e.mousePosition.y - _pressPos.y) > 8f) _moved = true;
                if (_moved)
                {
                    _scroll = Mathf.Clamp(_scroll - (e.mousePosition.y - _lastY), 0f, maxScroll);
                    _lastY = e.mousePosition.y;
                }

                e.Use();
            }
            else if (_press && e.type == EventType.MouseUp)
            {
                _press = false;
                e.Use();
                if (_moved || !ListArea.Contains(e.mousePosition)) return -1;
                float local = e.mousePosition.y - ListArea.y + _scroll;
                int index = Mathf.FloorToInt(local / RowStride);
                if (index >= 0 && index < count && local - index * RowStride <= RowHeight) return index;
            }

            return -1;
        }

        bool DrawButton(Rect rect, string label, Color fill)
        {
            Fill(rect, fill, rect.height * 0.5f);
            Outline(rect, DarkBrown, 4f, rect.height * 0.5f);
            Label(rect, label, _button, DarkBrown, 30);
            return GUI.Button(rect, GUIContent.none, _hit);
        }

        void DrawBackground(float dim)
        {
            if (_background == null) _background = Resources.Load<Texture2D>("MainScreen/main_bg");
            float ix = GameRunner.HorizontalEdgeInset;
            float iy = GameRunner.VerticalEdgeInset;
            var screen = new Rect(-ix, -iy, GameRunner.ReferenceWidth + ix * 2f, GameRunner.ReferenceHeight + iy * 2f);
            if (_background != null) GUI.DrawTexture(screen, _background, ScaleMode.ScaleAndCrop, false);
            else Fill(screen, new Color(0.12f, 0.14f, 0.16f, 1f), 0f);
            Fill(screen, new Color(0.03f, 0.04f, 0.06f, dim), 0f);
        }

        void EnsureStand(string id, Club club, StaffMember staff, Player player)
        {
            string key = (id ?? "") + ":" + (club != null ? club.EmblemIndex : -1);
            if (_standKey == key) return;
            if (_stand != null)
            {
                Object.Destroy(_stand);
                _stand = null;
            }

            _standKey = key;
            if (string.IsNullOrEmpty(id) || club == null) return;
            if (AvatarPhotos.Enabled && (staff != null || player != null))
            {
                _stand = staff != null
                    ? AvatarPhotos.Stand(staff, club.EmblemIndex, AvatarLibrary.SheetHeight, AvatarLibrary.OutfitOf(staff), true)
                    : AvatarPhotos.Stand(player.Name, player.Gender, club.EmblemIndex, AvatarLibrary.SheetHeight, true);
                if (_stand != null) return;
            }

            if (!_libraryLoaded)
            {
                _libraryLoaded = true;
                _avatars.Load();
            }

            if (!_avatars.Ready) return;
            if (staff != null)
            {
                _stand = _avatars.CreateStand(id, AvatarLibrary.Kit(club.EmblemIndex), AvatarLibrary.NaturalHair(id), AvatarLibrary.SheetHeight,
                    AvatarLibrary.OutfitOf(staff), talkFace: true, gender: staff.Gender);
            }
            else if (player != null)
            {
                // 選手の髪はメイン画面と同じく、ポジションのグループの色。
                var hair = PositionUtility.GroupColor(PositionUtility.GroupOf(player.BestPosition()));
                _stand = _avatars.CreateStand(id, AvatarLibrary.Kit(club.EmblemIndex), hair, AvatarLibrary.SheetHeight, talkFace: true, gender: player.Gender);
            }
        }

        /// <summary>中心が明るい金色の丸い光。</summary>
        void EnsureGlow()
        {
            if (_glow != null) return;
            const int size = 128;
            var pixels = new Color32[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - r;
                    float dy = y + 0.5f - r;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / r;
                    float a = Mathf.Clamp01(1f - d);
                    a *= a;
                    pixels[y * size + x] = new Color32(255, 224, 138, (byte)(a * 230f));
                }
            }

            _glow = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            _glow.SetPixels32(pixels);
            _glow.Apply(false, true);
        }

        void Label(Rect rect, string text, GUIStyle style, Color color, int size)
        {
            style.normal.textColor = color;
            style.fontSize = size;
            GUI.Label(rect, text ?? "", style);
        }

        static void Fill(Rect rect, Color color, float radius)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, radius);
        }

        static void Fill(Rect rect, Color color, Vector4 radius)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, Vector4.zero, radius);
        }

        static void Outline(Rect rect, Color color, float width, float radius)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, width, radius);
        }

        static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
        }

        void EnsureStyles(Font font)
        {
            if (_label != null && _font == font) return;
            _font = font;
            _label = new GUIStyle(GUI.skin.label)
            {
                font = font,
                alignment = TextAnchor.MiddleCenter,
                clipping = TextClipping.Overflow,
                wordWrap = false,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _title = new GUIStyle(_label) { fontStyle = FontStyle.Bold };
            _plate = new GUIStyle(_label);
            _speaker = new GUIStyle(_label);
            _message = new GUIStyle(_label) { alignment = TextAnchor.MiddleLeft, wordWrap = true };
            _cell = new GUIStyle(_label);
            _cellLeft = new GUIStyle(_label) { alignment = TextAnchor.MiddleLeft };
            _head = new GUIStyle(_label) { fontStyle = FontStyle.Bold };
            _button = new GUIStyle(_label) { fontStyle = FontStyle.Bold };
            _hit = new GUIStyle();
        }
    }
}
