// 자동 생성: 버프 목록 (Cooldown = 재사용 대기 초, GMS83 마스터 레벨) (GMS 83 공개 데이터 maplestory.io — 마스터 레벨 지속 시간, 메랜과 다르면 설정 창에서 고치면 됨)
// 아이콘은 프로그램에 넣지 않음 (2026-11-30, 스토어 심사 대비 — 게임 그림을 exe 에 담지 않음). 사이트 /img/bufficons/<id>.png 에서 받아 %APPDATA%\MapleSquad\icons 에 둠 (Refresh).
static class BuffCatalog
{
    public class Entry { public string Group; public int Id; public string Name; public int Seconds; public int Cooldown; public string Icon; }
    public static readonly Entry[] All = {
        new Entry { Group = "전사 공통", Id = 1001003, Name = "아이언 바디", Seconds = 300, Icon = "" },
        new Entry { Group = "히어로", Id = 1101004, Name = "소드 부스터", Seconds = 200, Icon = "" },
        new Entry { Group = "히어로", Id = 1101005, Name = "액스 부스터", Seconds = 200, Icon = "" },
        new Entry { Group = "히어로", Id = 1101006, Name = "분노", Seconds = 160, Icon = "" },
        new Entry { Group = "히어로", Id = 1101007, Name = "파워 가드", Seconds = 90, Icon = "" },
        new Entry { Group = "히어로", Id = 1111002, Name = "콤보 어택", Seconds = 200, Icon = "" },
        new Entry { Group = "히어로", Id = 1121002, Name = "스탠스", Seconds = 300, Icon = "" },
        new Entry { Group = "히어로", Id = 1121010, Name = "인레이지", Seconds = 240, Cooldown = 360, Icon = "" },
        new Entry { Group = "팔라딘", Id = 1201004, Name = "소드 부스터", Seconds = 200, Icon = "" },
        new Entry { Group = "팔라딘", Id = 1201005, Name = "둔기 부스터", Seconds = 200, Icon = "" },
        new Entry { Group = "팔라딘", Id = 1201006, Name = "위협", Seconds = 120, Icon = "" },
        new Entry { Group = "팔라딘", Id = 1201007, Name = "파워 가드", Seconds = 90, Icon = "" },
        new Entry { Group = "팔라딘", Id = 1221002, Name = "스탠스", Seconds = 300, Icon = "" },
        new Entry { Group = "다크나이트", Id = 1301004, Name = "스피어 부스터", Seconds = 200, Icon = "" },
        new Entry { Group = "다크나이트", Id = 1301005, Name = "폴암 부스터", Seconds = 200, Icon = "" },
        new Entry { Group = "다크나이트", Id = 1301006, Name = "아이언 월", Seconds = 300, Icon = "" },
        new Entry { Group = "다크나이트", Id = 1301007, Name = "하이퍼 바디", Seconds = 300, Icon = "" },
        new Entry { Group = "다크나이트", Id = 1321002, Name = "스탠스", Seconds = 300, Icon = "" },
        new Entry { Group = "다크나이트", Id = 1321007, Name = "비홀더", Seconds = 1200, Icon = "" },
        new Entry { Group = "마법사", Id = 2001002, Name = "매직 가드", Seconds = 600, Icon = "" },
        new Entry { Group = "마법사", Id = 2001003, Name = "매직 아머", Seconds = 400, Icon = "" },
        new Entry { Group = "마법사", Id = 2101001, Name = "메디테이션", Seconds = 200, Icon = "" },
        new Entry { Group = "마법사", Id = 2121004, Name = "인피니티", Seconds = 40, Cooldown = 600, Icon = "" },
        new Entry { Group = "마법사", Id = 2121002, Name = "마나 리플렉션", Seconds = 250, Icon = "" },
        new Entry { Group = "마법사", Id = 2121005, Name = "엘퀴네스", Seconds = 160, Icon = "" },
        new Entry { Group = "마법사", Id = 2221005, Name = "이프리트", Seconds = 160, Icon = "" },
        new Entry { Group = "배틀메이지", Id = 32121006, Name = "쉘터", Seconds = 40, Cooldown = 180, Icon = "" },   // 지속 40초 · 쿨 3분 (유저 2026-11-30 "일단"), 아이콘 = Downloads\쉘터.png
        new Entry { Group = "비숍", Id = 2301003, Name = "인빈서블", Seconds = 300, Icon = "" },
        new Entry { Group = "비숍", Id = 2301004, Name = "블레스", Seconds = 200, Icon = "" },
        new Entry { Group = "비숍", Id = 2311003, Name = "홀리 심볼", Seconds = 120, Icon = "" },
        new Entry { Group = "비숍", Id = 2311006, Name = "서먼 드래곤", Seconds = 140, Icon = "" },
        new Entry { Group = "비숍", Id = 2321003, Name = "바하뮤트", Seconds = 160, Icon = "" },
        new Entry { Group = "비숍", Id = 2321005, Name = "홀리 실드", Seconds = 40, Cooldown = 120, Icon = "" },
        new Entry { Group = "궁수", Id = 3001003, Name = "포커스", Seconds = 300, Icon = "" },
        new Entry { Group = "궁수", Id = 3101002, Name = "보우 부스터", Seconds = 200, Icon = "" },
        new Entry { Group = "궁수", Id = 3101004, Name = "소울 애로우", Seconds = 600, Icon = "" },
        new Entry { Group = "궁수", Id = 3201002, Name = "크로스보우 부스터", Seconds = 200, Icon = "" },
        new Entry { Group = "궁수", Id = 3121002, Name = "샤프 아이즈", Seconds = 300, Icon = "" },
        new Entry { Group = "궁수", Id = 3121008, Name = "집중", Seconds = 240, Cooldown = 360, Icon = "" },
        new Entry { Group = "궁수", Id = 3121006, Name = "피닉스", Seconds = 200, Icon = "" },
        new Entry { Group = "궁수", Id = 3221005, Name = "프리저", Seconds = 200, Icon = "" },
        new Entry { Group = "궁수", Id = 3121007, Name = "햄스트링", Seconds = 180, Icon = "" },
        new Entry { Group = "궁수", Id = 3221006, Name = "블라인드", Seconds = 180, Icon = "" },
        new Entry { Group = "도적", Id = 4001003, Name = "다크 사이트", Seconds = 200, Icon = "" },
        new Entry { Group = "도적", Id = 4101003, Name = "자벨린 부스터", Seconds = 200, Icon = "" },
        new Entry { Group = "도적", Id = 4101004, Name = "헤이스트", Seconds = 200, Icon = "" },
        new Entry { Group = "도적", Id = 4201002, Name = "대거 부스터", Seconds = 200, Icon = "" },
        new Entry { Group = "도적", Id = 4111001, Name = "메소 업", Seconds = 120, Icon = "" },
        new Entry { Group = "도적", Id = 4111002, Name = "쉐도우 파트너", Seconds = 180, Icon = "" },
        new Entry { Group = "도적", Id = 4211005, Name = "메소 가드", Seconds = 180, Icon = "" },
        new Entry { Group = "도적", Id = 4211003, Name = "픽파킷", Seconds = 180, Icon = "" },
        new Entry { Group = "도적", Id = 4121006, Name = "스피릿 자벨릿", Seconds = 120, Icon = "" },
        new Entry { Group = "도적", Id = 4221006, Name = "연막탄", Seconds = 60, Cooldown = 600, Icon = "" },
        new Entry { Group = "해적", Id = 5001005, Name = "대시", Seconds = 20, Icon = "" },
        new Entry { Group = "해적", Id = 5101006, Name = "너클 부스터", Seconds = 200, Icon = "" },
        new Entry { Group = "해적", Id = 5201003, Name = "건 부스터", Seconds = 200, Icon = "" },
        new Entry { Group = "해적", Id = 5111005, Name = "트랜스폼", Seconds = 120, Cooldown = 360, Icon = "" },
        new Entry { Group = "해적", Id = 5121003, Name = "슈퍼 트랜스폼", Seconds = 120, Cooldown = 240, Icon = "" },
        new Entry { Group = "해적", Id = 5121009, Name = "윈드 부스터", Seconds = 300, Icon = "" },
        new Entry { Group = "공통 4차", Id = 1121000, Name = "메이플 용사", Seconds = 900, Icon = "" },
        new Entry { Group = "공통 4차", Id = 1121011, Name = "용사의 의지 (1레벨)", Seconds = 0, Cooldown = 600, Icon = "" },   // 쿨타임만 (유저 2026-11-30: 1~5레벨 600·540·480·420·360초)
        new Entry { Group = "공통 4차", Id = 1121011, Name = "용사의 의지 (2레벨)", Seconds = 0, Cooldown = 540, Icon = "" },   // 쿨타임만 (유저 2026-11-30: 1~5레벨 600·540·480·420·360초)
        new Entry { Group = "공통 4차", Id = 1121011, Name = "용사의 의지 (3레벨)", Seconds = 0, Cooldown = 480, Icon = "" },   // 쿨타임만 (유저 2026-11-30: 1~5레벨 600·540·480·420·360초)
        new Entry { Group = "공통 4차", Id = 1121011, Name = "용사의 의지 (4레벨)", Seconds = 0, Cooldown = 420, Icon = "" },   // 쿨타임만 (유저 2026-11-30: 1~5레벨 600·540·480·420·360초)
        new Entry { Group = "공통 4차", Id = 1121011, Name = "용사의 의지 (5레벨)", Seconds = 0, Cooldown = 360, Icon = "" },   // 쿨타임만 (유저 2026-11-30: 1~5레벨 600·540·480·420·360초)
        new Entry { Group = "해적", Id = 5121010, Name = "타임 리프 (쿨타임)", Seconds = 0, Cooldown = 1200, Icon = "" },
        new Entry { Group = "비숍", Id = 2321006, Name = "리저렉션 (쿨타임)", Seconds = 0, Cooldown = 1800, Icon = "" },
        new Entry { Group = "보스 패턴", Id = 900128, Name = "유혹 (쿨타임)", Seconds = 0, Cooldown = 180, Icon = "" },   // 보스 유혹 3분 간격 = 쿨타임만 (유저 2026-11-30, 아이콘 = 유혹 이펙트 그림)
        new Entry { Group = "보스 패턴", Id = 900140, Name = "공반", Seconds = 30, Cooldown = 0, Icon = "" },   // 지속 30초 (유저 확인 2026-11-30)
        new Entry { Group = "보스 패턴", Id = 900141, Name = "마반", Seconds = 30, Cooldown = 0, Icon = "" },   // 지속 30초 (유저 확인 2026-11-30)
        new Entry { Group = "보스 패턴", Id = 900142, Name = "공마반", Seconds = 30, Cooldown = 0, Icon = "" },   // 지속 30초 (유저 확인 2026-11-30)
        new Entry { Group = "보스 패턴", Id = 900143, Name = "공무", Seconds = 30, Cooldown = 0, Icon = "" },   // 지속 30초 (유저 확인 2026-11-30)
        new Entry { Group = "보스 패턴", Id = 900144, Name = "마무", Seconds = 30, Cooldown = 0, Icon = "" },   // 지속 30초 (유저 확인 2026-11-30)
    };

    // ---- 사이트에 둔 버프 목록 (2026-11-30, 유저 ‘버프 목록은 사이트에 두고 쓰자, 사람들이 다시 안 받아도 되게’) ----
    // 프로그램이 켜질 때·버프 목록 창을 열 때 사이트 /data/buffs.txt 를 받아 %APPDATA%\MapleSquad\buffs_catalog.txt 에 저장하고 씀.
    // 아이콘은 /img/bufficons/<ID>.png 를 %APPDATA%\MapleSquad\icons 에 받아 둠. 못 받으면 위의 기본 목록(All)·기본 아이콘.
    static Entry[] remote;
    public class Change { public int Id, OldSec, NewSec, OldCool, NewCool; }
    /// 사이트 목록에서 시간·쿨타임이 바뀐 버프 (뒤 스레드에서 부름)
    public static System.Action<System.Collections.Generic.List<Change>> Changed;
    /// 저장된 버프 중 스킬 ID 가 같고 값이 예전 목록 값 그대로인 것만 새 값으로 (직접 고친 시간은 그대로). 바뀐 게 있으면 true
    public static bool Apply(System.Collections.Generic.IEnumerable<Buff> buffs, System.Collections.Generic.List<Change> changes)
    {
        bool any = false;
        foreach (var b in buffs)
            foreach (var c in changes)
            {
                if (b.Icon != c.Id) continue;
                if (b.Seconds == c.OldSec && c.NewSec != c.OldSec) { b.Seconds = c.NewSec; any = true; }
                if (b.Cooldown == c.OldCool && c.NewCool != c.OldCool) { b.Cooldown = c.NewCool; any = true; }
            }
        return any;
    }
    static readonly object gate = new object();
    static bool refreshing;
    public static Entry[] Current { get { var r = remote; return r != null && r.Length > 0 ? r : All; } }
    static string Dir { get { return System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.ApplicationData), "MapleSquad"); } }
    static string CacheFile { get { return System.IO.Path.Combine(Dir, "buffs_catalog.txt"); } }
    static string IconDir { get { return System.IO.Path.Combine(Dir, "icons"); } }

    static Entry[] Parse(string text)
    {
        var list = new System.Collections.Generic.List<Entry>();
        foreach (var raw in text.Replace("\r", "").Split('\n'))
        {
            string line = raw.TrimStart((char)0xFEFF);
            if (line.Trim() == "" || line.StartsWith("#")) continue;
            var f = line.Split('\t');
            int id, sec, cool;
            if (f.Length < 5 || !int.TryParse(f[1].Trim(), out id) || !int.TryParse(f[3].Trim(), out sec) || !int.TryParse(f[4].Trim(), out cool)) continue;
            if (f[2].Trim() == "" || sec < 0 || cool < 0 || (sec == 0 && cool == 0)) continue;
            list.Add(new Entry { Group = f[0].Trim(), Id = id, Name = f[2].Trim(), Seconds = sec, Cooldown = cool, Icon = "" });
        }
        return list.ToArray();
    }

    // 저장해 둔 목록 먼저 (켜자마자 바로 쓰게), 그다음 사이트에서 새로 받음 (뒤에서)
    public static void Refresh(string site)
    {
        try { if (remote == null && System.IO.File.Exists(CacheFile)) remote = Parse(System.IO.File.ReadAllText(CacheFile, System.Text.Encoding.UTF8)); } catch { }
        lock (gate) { if (refreshing) return; refreshing = true; }
        System.Threading.ThreadPool.QueueUserWorkItem(delegate
        {
            try
            {
                byte[] raw = GetBytes(site + "/data/buffs.txt");
                string text = raw == null ? null : System.Text.Encoding.UTF8.GetString(raw);
                var list = text == null ? null : Parse(text);
                if (list != null && list.Length > 0)
                {
                    var before = Current;
                    remote = list;
                    // 1.6.3: 시간·쿨타임이 바뀐 버프를 알림 → 저장된 버프 중 예전 값 그대로인 것만 새 값으로 (유저 2026-12-21 ‘메소 가드 180초’)
                    var changed = new System.Collections.Generic.List<Change>();
                    foreach (var e in list)
                        foreach (var o in before)
                            if (o.Id == e.Id && e.Id > 0 && (o.Seconds != e.Seconds || o.Cooldown != e.Cooldown))
                            { changed.Add(new Change { Id = e.Id, OldSec = o.Seconds, NewSec = e.Seconds, OldCool = o.Cooldown, NewCool = e.Cooldown }); break; }
                    var cb = Changed;
                    if (changed.Count > 0 && cb != null) try { cb(changed); } catch { }
                    try { System.IO.Directory.CreateDirectory(Dir); System.IO.File.WriteAllText(CacheFile, text, new System.Text.UTF8Encoding(false)); } catch { }
                    // 아이콘: 사이트 그림을 받아 둠 (하루 지난 것은 다시 — 사이트에서 그림을 바꿔도 따라감)
                    var done = new System.Collections.Generic.HashSet<int>();
                    foreach (var e in list)
                    {
                        if (e.Id <= 0 || !done.Add(e.Id)) continue;
                        string f = System.IO.Path.Combine(IconDir, e.Id + ".png");
                        try { if (System.IO.File.Exists(f) && (System.DateTime.Now - System.IO.File.GetLastWriteTime(f)).TotalHours < 24) continue; } catch { }
                        byte[] png = GetBytes(site + "/img/bufficons/" + e.Id + ".png");
                        if (png == null || png.Length < 8 || png[1] != 0x50) continue;   // PNG 아니면 버림
                        try { System.IO.Directory.CreateDirectory(IconDir); System.IO.File.WriteAllBytes(f, png); } catch { }
                        lock (cache) cache.Remove(e.Id);
                    }
                }
            }
            catch { }
            finally { lock (gate) refreshing = false; }
        });
    }

    static byte[] GetBytes(string url)
    {
        try
        {
            var req = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(url);
            req.Timeout = 8000; req.ReadWriteTimeout = 8000; req.UserAgent = "MapleSquadKeys";
            using (var res = (System.Net.HttpWebResponse)req.GetResponse())
            using (var s = res.GetResponseStream())
            using (var ms = new System.IO.MemoryStream()) { s.CopyTo(ms); return (int)res.StatusCode == 200 ? ms.ToArray() : null; }
        }
        catch { return null; }
    }

    static readonly System.Collections.Generic.Dictionary<int, System.Drawing.Image> cache = new System.Collections.Generic.Dictionary<int, System.Drawing.Image>();
    public static System.Drawing.Image IconOf(int id)
    {
        if (id <= 0) return null;
        if (id == 2201001) id = 2101001;   // 메디테이션 (썬콜) → 하나로 합친 ‘메디테이션’ — 예전에 저장한 버프도 아이콘 보이게
        if (id == 3201004) id = 3101004;   // 소울 애로우 (석궁) → ‘소울 애로우’
        System.Drawing.Image img;
        lock (cache) if (cache.TryGetValue(id, out img)) return img;
        img = null;
        // 1) 사이트에서 받아 둔 그림 2) 프로그램에 들어 있는 기본 그림
        try
        {
            string f = System.IO.Path.Combine(IconDir, id + ".png");
            if (System.IO.File.Exists(f)) img = System.Drawing.Image.FromStream(new System.IO.MemoryStream(System.IO.File.ReadAllBytes(f)));
        }
        catch { img = null; }
        if (img == null)
            foreach (var e in All) if (e.Id == id && e.Icon != "")
                try { img = System.Drawing.Image.FromStream(new System.IO.MemoryStream(System.Convert.FromBase64String(e.Icon))); break; } catch { }
        lock (cache) cache[id] = img;
        return img;
    }
}
