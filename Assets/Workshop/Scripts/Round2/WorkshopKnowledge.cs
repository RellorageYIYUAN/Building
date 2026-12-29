using System;

namespace Workshop.Round2
{
    // One source for the six-step work order and the codex. Both read the same success explanations.
    public sealed class KnowledgeEntry
    {
        public readonly int Stage;
        public readonly string PartId;
        public readonly string Title;
        public readonly string Question;
        // Timed-race wording of the same task: no component name before the player asks for the active hint.
        public readonly string RacePrompt;
        public readonly string Hint;
        public readonly string Explanation;
        public readonly string CodexName;
        public readonly string Focus;
        public readonly string Thumbnail;
        public readonly int UnlockAt;

        public KnowledgeEntry(int stage, string partId, string title, string question, string racePrompt, string hint, string explanation,
            string codexName, string focus, string thumbnail, int unlockAt)
        {
            Stage = stage;
            PartId = partId;
            Title = title;
            Question = question;
            RacePrompt = racePrompt;
            Hint = hint;
            Explanation = explanation;
            CodexName = codexName;
            Focus = focus;
            Thumbnail = thumbnail;
            UnlockAt = unlockAt;
        }
    }

    public static class WorkshopKnowledge
    {
        public const int StageCount = 6;
        public const int PieceCount = 9;
        public const string SuccessHeading = "营造成功！";

        // Card name, observation focus, B thumbnail file and the ordinary cumulative count that unlocks it.
        public static readonly KnowledgeEntry[] Entries =
        {
            new(1, "Base_01", "抬高殿身",
                "雨后院子里积了水。先放哪一件，能让殿内地面高出庭院？",
                "雨后院子里积了水。先放哪一件，能让殿内地面高出庭院？",
                "找一块宽而平的浅色石座，正面有台阶，顶面有四个圆印。把它放在案心。",
                "这座石台叫台基。它把殿身抬离地面，有助于防潮。你刚才看到的台阶，就是登上台基的路。",
                "台基", "台阶与防潮", "Codex_Base.png", 1),
            new(2, "Pillar_01", "四角承重",
                "台基上有四个圆印。该立起哪四件构件，才能把上方梁架的重量传下来？",
                "地面上的四个圆印还空着。该立起哪四件构件，才能把上方架子的重量安稳传下来？",
                "找四根朱红色的圆木，浅色石脚朝下。每个圆印上立一根，先放哪根都可以。",
                "四根立柱撑起梁架，把重量传给脚下的柱础。看看每根红柱下方，那块浅色的石头就是柱础。",
                "立柱与柱础", "四柱齐才解锁，观察柱脚", "Codex_Pillar.png", 5),
            new(3, "Frame_01", "横连四柱",
                "四柱已立，请寻找能够将四根立柱横向连接起来的构件。",
                "四根高柱已立稳，请找出能把它们横向连成一圈的构件。",
                "比较两件青绿色构件。找四边平直、中间镂空的长方框，让它的四角对准柱头。",
                "额枋是连接柱子的横向构件。沿着柱头看一圈，模型把四边的额枋合成了一个框。",
                "额枋", "横连柱头", "Codex_Frame.png", 6),
            new(4, "Bracket_01", "托住飞檐",
                "屋檐要伸到柱子外面。额枋之上，还要装哪一层来托住伸出去的屋檐？",
                "上一层的框已经装稳。还要装哪一层，才能托住伸到柱子外面的屋檐？",
                "找边缘像阶梯一样、越往上越向外伸的那一圈小木块。把整圈叠到刚装好的框上。",
                "这一层叫斗栱。方块形的“斗”和弓形的“栱”交错叠放，一层层向外伸，托住屋檐。",
                "斗栱", "层层出挑", "Codex_Bracket.png", 7),
            new(5, "Roof_01", "引雨出檐",
                "如果这时下起雨，盖上哪一件，能让雨水顺着斜面流到檐外？",
                "如果这时下起雨，盖上哪一件，能让雨水顺着斜面流到檐外？",
                "找铺满金黄瓦片、上下有两层檐口的那一件。把它盖在斗栱上，最高处的长条平面要朝上。",
                "雨水顺着倾斜的瓦面流向檐口。从侧面数一数，这座殿的屋顶有上下两层屋檐，这种做法叫重檐。",
                "重檐屋顶", "屋面排水与两层檐口", "Codex_Roof.png", 8),
            new(6, "Ridge_01", "合拢屋面",
                "最后一件要护住前后两片屋面相接的地方。它该安在低处的檐角，还是屋顶最高的横线上？",
                "最后一件要护住前后两片屋面相接的地方。它该安在低处的檐角，还是最高处的横线上？",
                "拿起两端各有一只兽形装饰的长条，沿着两片瓦坡相接的横线放平。",
                "两片屋面在最高处相交，形成正脊。正脊两端的兽形构件叫正吻，既能封护接缝、防止渗水，也装饰了屋顶。",
                "正脊与正吻", "两坡交汇与两端封护", "Codex_Ridge.png", 9)
        };

        public static KnowledgeEntry ForStage(int stage)
        {
            if (stage < 1 || stage > StageCount) throw new ArgumentOutOfRangeException(nameof(stage));
            return Entries[stage - 1];
        }

        // Which stage a cumulative ordinary count just completed: 1, 5, 6, 7, 8, 9 map to stages 1..6. Other counts are 0.
        public static int CompletedStage(int placedTotal)
        {
            for (int i = 0; i < Entries.Length; i++)
                if (Entries[i].UnlockAt == placedTotal && Entries[i].Stage == i + 1)
                    return i + 1;
            return 0;
        }
    }
}
