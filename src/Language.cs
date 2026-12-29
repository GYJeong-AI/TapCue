using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;

namespace TapCue;

static class L {
    public static readonly string[] Codes=["ko","en","ja","zh-CN"];
    public static readonly string[] Names=["한국어","English","日本語","简体中文"];
    public static int Current {get;set;}
    public const int SystemIndex=4;
    public static int Preference {get;private set;}=SystemIndex;
    public static int Resolve(int index){
        if(index>=0&&index<SystemIndex)return index;
        return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName switch{"ko"=>0,"ja"=>2,"zh"=>3,_=>1};
    }
    static string PathName=>Path.Combine(Data.Folder,"language.txt");
    internal static void Load(){
        string code="system";
        try{if(File.Exists(PathName))code=File.ReadAllText(PathName).Trim();}catch(IOException){}catch(UnauthorizedAccessException){}
        int i=Array.IndexOf(Codes,code);
        Preference=i<0?SystemIndex:i;
        Current=Resolve(Preference);
    }
    internal static void Save(int index){
        Directory.CreateDirectory(Data.Folder);
        File.WriteAllText(PathName,index==SystemIndex?"system":Codes[index]);
        Preference=index;
    }
    public static string S(string key)=>Current==0?key:Translations[key][Current-1];
    public static string F(string key,params object[] args)=>string.Format(CultureInfo.InvariantCulture,S(key),args);
    public static void Apply(System.Windows.Window window){
        window.Language=XmlLanguage.GetLanguage(Codes[Current]);
        window.Resources["TargetLabel"]=S("대상");
        window.Resources["LocateLabel"]=S("선택 영역 표시");
        window.Resources["CaptureLabel"]=S("캡처")+"   Ctrl+Alt+F9";
        window.Resources["CaptureTip"]=S("선택한 화면이나 창을 캡처합니다.");
        window.Resources["LanguageLabel"]=Names[Current];
        window.Resources["Txt187"]=S("TapCue   ·   장면 편집");
        window.Resources["Txt188"]=S("새로고침");
        window.Resources["Txt110"]=S("대상 창");
        window.Resources["Txt189"]=S("실행할 창을 선택하세요. 감시 중에는 대상 앱이 맨 앞에 있어야 합니다.");
        window.Resources["Txt190"]=S("연습 창");
        window.Resources["Txt191"]=S("열기");
        window.Resources["Txt192"]=S("저장");
        window.Resources["Txt193"]=S("새로 만들기");
        window.Resources["Txt194"]=S("앱 정보");
        window.Resources["Txt195"]=S("장면");
        window.Resources["Txt196"]=S("복제");
        window.Resources["Txt197"]=S("삭제");
        window.Resources["Txt198"]=S("↑ 위로");
        window.Resources["Txt199"]=S("↓ 아래로");
        window.Resources["Txt200"]=S("＋  사진 등록");
        window.Resources["Txt201"]=S("창 캡처   Ctrl Alt F9");
        window.Resources["Txt202"]=S("클릭 후 대상 앱을 앞으로 가져오세요. 단축키는 즉시 촬영합니다.");
        window.Resources["Txt203"]=S("다음 장면 추가");
        window.Resources["Txt204"]=S("추가한 사진을 선택한 장면에 자동으로 연결합니다.");
        window.Resources["Txt80"]=S("전체");
        window.Resources["Txt205"]=S("하단 확대");
        window.Resources["Txt27"]=S("장면 편집");
        window.Resources["Txt206"]=S("찾을 곳");
        window.Resources["Txt207"]=S("누를 곳");
        window.Resources["Txt208"]=S("보조 조건");
        window.Resources["Txt209"]=S("제외");
        window.Resources["Txt210"]=S("검색 범위");
        window.Resources["Txt211"]=S("지우기");
        window.Resources["Txt212"]=S("되돌리기");
        window.Resources["Txt213"]=S("좌표");
        window.Resources["Txt214"]=S("드래그로 지정 · Shift로 다시 그리기 · 방향키로 이동");
        window.Resources["Txt215"]=S("첫 장면을 등록하세요");
        window.Resources["Txt216"]=S("화면을 캡처하거나 사진을 불러오세요.");
        window.Resources["Txt217"]=S("연습 창으로 시작");
        window.Resources["Txt218"]=S("동작");
        window.Resources["Txt219"]=S("인식 · 연결");
        window.Resources["Txt220"]=S("공통");
        window.Resources["Txt221"]=S("점 시험");
        window.Resources["Txt222"]=S("사진의 클릭 예정 위치를 표시합니다.");
        window.Resources["Txt223"]=S("미리보기");
        window.Resources["Txt224"]=S("대상 창에서 인식해 위치를 기록합니다. 입력은 보내지 않습니다.");
        window.Resources["Txt175"]=S("실제 1회");
        window.Resources["Txt167"]=S("자동 실행");
        window.Resources["Txt181"]=S("일시정지");
        window.Resources["Txt7"]=S("■  중지");
        window.Resources["Txt225"]=S("기록");
        window.Resources["Txt183"]=S("편집 중");
        window.Resources["Txt226"]=S("입력 없음");
        window.Resources["Txt227"]=S("닫기");
        window.Resources["Txt228"]=S("이미지 인식 기반의 Windows 화면 자동화 도구");
        window.Resources["Txt229"]=S("개발자 및 지원");
        window.Resources["Txt230"]=S("외부 링크는 기본 브라우저에서 열립니다.");
        window.Resources["Txt231"]=S("오픈소스 라이선스");
        window.Resources["Txt232"]=S("라이선스 및 고지문 보기");
    }
    internal static readonly Dictionary<string,string[]> Translations=new(){
        ["시스템 설정"]=["System default","システム設定","跟随系统"],
        ["캡처"]=["Capture","撮影","截图"],
        ["대상"]=["Target","対象","目标"],
        ["선택 영역 표시"]=["Show capture area","対象範囲を表示","显示所选区域"],
        ["선택한 화면이나 창을 캡처합니다."]=["Capture the selected screen or window.","選択した画面または画面を撮影します。","截取所选屏幕或窗口。"],
        ["선택한 화면에서 사용할 창을 앞으로 가져오세요."]=["Bring the intended window to the front on the selected display.","選んだ画面で対象のウィンドウを前面にしてください。","请将目标窗口置于所选屏幕的前台。"],
        ["전체 화면을 확인하고 시작 시 맨 앞에 있는 창 안에서만 클릭합니다."]=["Scans the full screen. Clicks stay inside the window in front at start.","画面全体を検索し、開始時に最前面のウィンドウ内だけをクリックします。","检查整个屏幕，仅在启动时位于前台的窗口内点击。"],
        ["대상을 고르면 캡처할 영역에 테두리가 표시됩니다."]=["Choose a target to highlight its capture area.","対象を選ぶと撮影範囲を枠で表示します。","选择目标后会显示截图范围的边框。"],
        ["전체 화면"]=["Full screen","画面全体","全屏"],
        ["언어"]=["Language","言語","语言"],
        ["자동 복구 실패 · "] = ["Restore failed · ","復元に失敗しました · ","恢复失败 · "],
        [" · 기존 파일을 백업한 뒤 새 프로필을 만드세요."] = [" · Back up your file and create a new profile."," · ファイルをバックアップして新規作成してください。"," · 请备份原文件并新建配置。"],
        ["창을 선택하세요. 연습 창에서는 START → FINISH를 시험할 수 있습니다."] = ["Select a window or try START → FINISH in Practice.","対象のウィンドウを選ぶか、練習で START → FINISH を試せます。","请选择窗口，或在练习窗口试用 START → FINISH。"],
        ["중지 키 사용 중 · 공통 설정에서 다른 키를 선택하세요."] = ["Stop shortcut in use. Change it in Settings.","停止キーは使用中です。設定で変更してください。","停止快捷键已被占用，请在设置中更改。"],
        ["일부 단축키가 사용 중입니다. 버튼으로도 조작할 수 있습니다."] = ["Some shortcuts are busy. Use the buttons instead.","一部のキーが使用中です。ボタンも利用できます。","部分快捷键已被占用，可使用按钮。"],
        ["TapCue 열기"] = ["Open TapCue","TapCue を開く","打开 TapCue"],
        ["중지"] = ["Stop","停止","停止"],
        ["■  중지"] = ["■  Stop","■  停止","■  停止"],
        ["편집 중   ·   중지 Ctrl + Alt + F"] = ["Editing   ·   Stop Ctrl + Alt + F","編集中   ·   停止 Ctrl + Alt + F","编辑中   ·   停止 Ctrl + Alt + F"],
        ["마지막 미리보기 · 주황색 원 안의 십자가가 예정 위치입니다"] = ["Last preview · Orange crosshairs mark the click","前回のプレビュー · オレンジの十字がクリック位置です","上次预览 · 橙色十字标记点击位置"],
        ["변경한 설정은 재개 시 적용됩니다."] = ["Changes apply when you resume.","再開時に変更を反映します。","恢复运行后更改将生效。"],
        ["자동 저장 실패 · "] = ["Autosave failed · ","自動保存に失敗しました · ","自动保存失败 · "],
        ["TapCue 프로필|*.tapcue"] = ["TapCue profile|*.tapcue","TapCue プロファイル|*.tapcue","TapCue 配置|*.tapcue"],
        ["내 장면.tapcue"] = ["My scenes.tapcue","マイシーン.tapcue","我的场景.tapcue"],
        ["저장됨 · "] = ["Saved · ","保存しました · ","已保存 · "],
        ["현재 장면을 교체합니다. 필요한 경우 먼저 저장하세요.\n계속할까요?"] = ["This replaces your scenes. Save them first if needed.\nContinue?","現在のシーンを置き換えます。必要なら先に保存してください。\n続けますか？","此操作将替换当前场景。如有需要，请先保存。\n继续吗？"],
        ["TapCue 프로필|*.tapcue;*.bak"] = ["TapCue profile|*.tapcue;*.bak","TapCue プロファイル|*.tapcue;*.bak","TapCue 配置|*.tapcue;*.bak"],
        ["불러왔습니다. 대상 창을 선택하세요."] = ["Loaded. Select a window.","読み込みました。ウィンドウを選択してください。","已加载，请选择窗口。"],
        ["창이 없습니다. 대상 앱을 열고 새로고침하세요."] = ["No windows. Open an app and refresh.","アプリを開いて更新してください。","未找到窗口，请打开应用后刷新。"],
        ["대상 창을 선택하세요."] = ["Choose a target window.","対象ウィンドウを選択してください。","请选择目标窗口。"],
        ["연습 창을 확인하세요."] = ["Check the practice window.","練習ウィンドウを確認してください。","请检查练习窗口。"],
        ["연습 모드 · 자동 실행을 누르면 연습 창에서 두 버튼을 클릭합니다."] = ["Practice · Run clicks START and FINISH in the practice window.","練習 · 実行すると START と FINISH を順にクリックします。","练习 · 点击运行后将依次点击 START 和 FINISH。"],
        ["사용 안 함"] = ["Disabled","無効","已停用"],
        ["■  정지 조건"] = ["■  Stop rule","■  停止条件","■  停止条件"],
        ["↳  연결"] = ["↳  Linked","↳  連携","↳  关联"],
        ["독립"] = ["Standalone","単独","独立"],
        ["회"] = ["×","回","次"],
        ["장면 편집"] = ["Scene editor","シーン編集","场景编辑"],
        ["사진|*.png;*.jpg;*.jpeg;*.bmp"] = ["Images|*.png;*.jpg;*.jpeg;*.bmp","画像|*.png;*.jpg;*.jpeg;*.bmp","图片|*.png;*.jpg;*.jpeg;*.bmp"],
        ["프로필당 최대 100개입니다."] = ["Up to 100 scenes per profile.","1 プロファイルにつき最大 100 シーンです。","每个配置最多 100 个场景。"],
        ["글자·아이콘을 드래그해 찾을 곳을 정하세요. 누를 곳은 자동 제안됩니다."] = ["Drag over text or an icon. A click area will be suggested.","文字やアイコンを囲むとクリック範囲を提案します。","拖选文字或图标，自动推荐点击区域。"],
        [" 복사"] = [" copy"," のコピー"," 副本"],
        [" 장면과 이 장면으로 향하는 연결을 삭제할까요?"] = [" and its incoming links will be removed. Continue?"," とこのシーンへのリンクを削除しますか？"," 及其传入链接将被删除。继续吗？"],
        ["장면 삭제 · 공통 탭에서 삭제 직전 상태로 복원할 수 있습니다."] = ["Scene removed. Undo the deletion in Settings.","シーンを削除しました。設定から元に戻せます。","场景已删除，可在设置中撤销。"],
        ["먼저 상단에서 대상 창을 선택하세요."] = ["Select a window at the top first.","上部でウィンドウを選んでください。","请先在上方选择窗口。"],
        ["10초 이내에 대상 창으로 전환하세요. 1초 후 촬영합니다."] = ["Switch to the window within 10 s. Capture follows 1 s later.","10 秒以内に対象に切り替えてください。1 秒後に撮影します。","请在 10 秒内切换到目标窗口，1 秒后截图。"],
        ["검은 화면입니다. 공통 설정에서 캡처 방식을 확인하세요."] = ["Black frame. Check capture settings.","画面が黒いため、キャプチャ方法を確認してください。","检测到黑屏，请检查截图方式。"],
        ["캡처 "] = ["Capture ","キャプチャ ","截图 "],
        ["촬영 실패 · "] = ["Capture failed · ","撮影に失敗しました · ","截图失败 · "],
        ["{0} ~ {1} 정수를 입력하세요."] = ["Enter an integer from {0} to {1}.","{0} ～ {1} の整数を入力してください。","请输入 {0} 到 {1} 的整数。"],
        ["■ 정지 조건"] = ["■ Stop rule","■ 停止条件","■ 停止条件"],
        ["↳ 연결"] = ["↳ Linked","↳ 連携","↳ 关联"],
        ["장면 이름"] = ["Scene name","シーン名","场景名称"],
        ["이름을 입력하세요."] = ["Enter a name.","名前を入力してください。","请输入名称。"],
        ["이 장면 사용"] = ["Enable scene","このシーンを有効にする","启用此场景"],
        ["언제 찾을까요?"] = ["When to check","確認するタイミング","检查时机"],
        ["확인 주기"] = ["Scan interval","確認間隔","检查间隔"],
        ["공통 주기 사용"] = ["Use default interval","共通の間隔を使う","使用默认间隔"],
        ["연결 대기 중에는 이전 장면의 빠른 확인 주기가 적용됩니다."] = ["Linked scenes use the previous scene’s fast scan interval.","連携待ちでは前のシーンの高速確認間隔を使います。","等待关联场景时使用上个场景的快速检查间隔。"],
        ["찾았을 때"] = ["On match","一致したとき","匹配时"],
        ["누르는 방식"] = ["Click mode","クリック方法","点击方式"],
        ["무작위 위치"] = ["Random","ランダム","随机位置"],
        ["중앙"] = ["Center","中央","中心"],
        ["더블클릭"] = ["Double-click","ダブルクリック","双击"],
        ["클릭 횟수"] = ["Clicks","クリック回数","点击次数"],
        ["첫 클릭 대기"] = ["Initial delay","初回の待ち時間","首次等待"],
        ["클릭 간격"] = ["Click interval","クリック間隔","点击间隔"],
        ["0.18초"] = ["0.18s","0.18秒","0.18秒"],
        ["1초"] = ["1s","1秒","1秒"],
        ["30초"] = ["30s","30秒","30秒"],
        ["1분"] = ["1min","1分","1分钟"],
        ["발견하면 클릭 없이 일시정지합니다."] = ["Pause on match without clicking.","一致時にクリックせず一時停止します。","匹配后暂停，不点击。"],
        ["인식 즉시 한 번 클릭"] = ["Click once on match","一致したらすぐ 1 回クリック","匹配后立即点击一次"],
        [" 뒤 한 번 클릭"] = [" delay, then one click","後に 1 回クリック","后点击一次"],
        ["{0}회 · 마지막 클릭까지 최소 {1}"] = ["{0} clicks · at least {1} until the last click","{0} 回 · 最後まで最短 {1}","点击 {0} 次 · 至少需要 {1}"],
        ["  ·  세션 시간 초과"] = ["  ·  Exceeds session limit","  ·  制限時間超過","  ·  超过运行时限"],
        ["기본 단위는 초입니다. 예) 30초, 1분 30초"] = ["Seconds by default. Try 30s or 1min 30s.","単位なしは秒です。例 0.18秒、30秒、1分30秒","默认单位为秒。例如 0.18秒、30秒、1分钟30秒。"],
        ["안쪽 여백 (%)"] = ["Inset (%)","内側の余白 (%)","内边距 (%)"],
        ["재실행"] = ["Repeat","繰り返し","重复"],
        ["반복 조건"] = ["Repeat when","繰り返し条件","重复条件"],
        ["재진입 시"] = ["Reappears","再表示時","重新出现时"],
        ["한 번만"] = ["Once only","一度のみ","仅一次"],
        ["화면 유지 중"] = ["While visible","表示中","显示期间"],
        ["최소 대기"] = ["Cooldown","最短間隔","最短间隔"],
        ["최대 묶음 수"] = ["Max runs","最大実行回数","最大执行次数"],
        ["0은 묶음 수 제한 없음. 공통 안전 한도는 유지됩니다."] = ["0 means unlimited runs. Safety limits still apply.","0 なら回数制限なし。安全上の上限は有効です。","0 表示不限次数，安全限制仍有效。"],
        ["검색 조건"] = ["Match settings","検索条件","匹配条件"],
        ["찾을 범위"] = ["Search in","検索範囲","搜索范围"],
        ["우선 영역 → 전체"] = ["Area → full","範囲 → 全体","区域 → 全屏"],
        ["지정 영역만"] = ["Area only","指定範囲のみ","仅指定区域"],
        ["전체"] = ["Fit","全体","全部"],
        ["실행 조건"] = ["Trigger","実行条件","触发条件"],
        ["독립 실행"] = ["Standalone","単独実行","独立运行"],
        ["연결 전용"] = ["Linked only","連携のみ","仅关联"],
        ["정지 조건"] = ["Stop rule","停止条件","停止条件"],
        ["우선순위"] = ["Priority","優先度","优先级"],
        ["일치 기준 (%)"] = ["Match (%)","一致率 (%)","匹配度 (%)"],
        ["후보 차이 (%p)"] = ["Score gap (pp)","候補の差 (pt)","分差 (百分点)"],
        ["높은 우선순위부터 검사합니다. 보조 조건은 같은 화면에서 반드시 찾아야 하는 두 번째 모양입니다."] = ["Higher priorities run first. A secondary match must also appear in the same frame.","優先度の高い順に確認します。補助条件も同じ画面に必要です。","优先检查高优先级场景，辅助条件须同时出现。"],
        ["다음 장면"] = ["Next scene","次のシーン","下个场景"],
        ["왼쪽의 ‘다음 장면 추가’로 연결할 수 있습니다."] = ["Choose Add next scene on the left to link one.","左の「次を追加」で連携できます。","点击左侧的“添加下一场景”建立关联。"],
        ["빠른 확인"] = ["Fast scan","高速確認","快速检查"],
        ["대기 만료"] = ["Timeout","待機上限","等待超时"],
        ["연결 시간 초과 시 일시정지"] = ["Pause on link timeout","連携が時間切れなら一時停止","关联超时后暂停"],
        ["연결 전용 장면은 이전 장면이 실행된 뒤에만 찾습니다. 정지 조건 장면은 클릭하지 않습니다."] = ["Linked scenes wait for the previous action. Stop rules never click.","連携専用シーンは前の操作後に検索します。停止条件ではクリックしません。","仅关联场景在上一步执行后检查。停止条件不会点击。"],
        ["현재 사진에서 인식 검사"] = ["Test this image","この画像でテスト","测试当前图片"],
        ["배치별 대체 사진"] = ["Alternate layouts","別のレイアウト","备用布局"],
        ["동작은 공유하고 사진별로 위치를 지정합니다. 편집할 사진을 누르면 맨 앞으로 가져옵니다."] = ["Share actions across images. Choose an image to bring it forward and edit its regions.","動作は共通です。画像を選ぶと前面で範囲を編集できます。","各图片共用动作。选中图片即可置顶并编辑区域。"],
        ["대체 사진 {0} 편집"] = ["Edit alternate {0}","別画像 {0} を編集","编辑备用图片 {0}"],
        [" · 미지정"] = [" · Unset"," · 未設定"," · 未设置"],
        ["＋ 대체 사진 등록"] = ["＋ Add alternate","＋ 別画像を追加","＋ 添加备用图片"],
        ["현재 사진 교체 · 기존 영역 유지"] = ["Replace image, keep areas","範囲を保って画像を変更","替换图片并保留区域"],
        ["현재 사진 제거"] = ["Remove this image","この画像を削除","删除当前图片"],
        ["현재 사진을 제거하고 첫 번째 대체 사진을 사용합니다."] = ["Remove this image and use the first alternate?","この画像を削除し、最初の別画像を使いますか？","删除当前图片并使用第一张备用图片吗？"],
        ["다른 장면에 동작 일괄 적용"] = ["Copy action to scenes","他のシーンに動作をコピー","批量应用到其他场景"],
        ["사진을 등록하면 횟수와 간격을 설정할 수 있습니다."] = ["Add an image to set clicks and intervals.","画像を追加すると回数と間隔を設定できます。","添加图片后可设置次数和间隔。"],
        ["사진을 먼저 등록하세요."] = ["Add an image first.","まず画像を追加してください。","请先添加图片。"],
        ["ⓘ   앱 정보"] = ["ⓘ   About","ⓘ   アプリ情報","ⓘ   关于"],
        ["화면 캡처"] = ["Screen capture","画面キャプチャ","屏幕截图"],
        ["방식"] = ["Source","方式","方式"],
        ["대상 창"] = ["Window","ウィンドウ","目标窗口"],
        ["모니터 전체"] = ["Full monitor","モニター全体","整个显示器"],
        ["보이는 창 복사"] = ["Visible area","表示部分のみ","可见区域"],
        ["모니터 전체를 찾아도 선택한 창 안에서만 클릭합니다. 창 복사는 가려진 부분을 볼 수 없습니다."] = ["Full monitor scans only click in the selected window. Visible area cannot capture hidden content.","モニター全体を探してもクリックは対象内のみです。表示部分のみでは隠れた箇所は取得できません。","即使检查整个显示器，也只点击目标窗口。可见区域模式无法捕获被遮挡的内容。"],
        ["표시 영역 설정 · 검은 띠 보정"] = ["Set area · Trim black bars","表示範囲を設定・黒帯を補正","设置显示区域 · 修正黑边"],
        ["전체 영역으로 복원"] = ["Reset to full area","全体に戻す","恢复完整区域"],
        ["표시 영역 전체로 복원"] = ["Full area restored","全体に戻しました","已恢复完整区域"],
        ["여러 배율에서 찾기"] = ["Match at multiple scales","複数の倍率で検索","多倍率匹配"],
        ["단색 배경"] = ["Solid background","単色の背景","纯色背景"],
        ["공통 시간"] = ["Timing","共通の時間設定","通用时间"],
        ["기본 확인 주기"] = ["Default scan","標準の間隔","默认间隔"],
        ["2초"] = ["2s","2秒","2秒"],
        ["5분"] = ["5min","5分","5分钟"],
        ["시작 전 대기"] = ["Start delay","開始まで","启动延迟"],
        ["연속 확인 수"] = ["Confirmations","連続確認数","连续确认次数"],
        ["재확인 간격"] = ["Recheck delay","再確認間隔","复查间隔"],
        ["이탈 확인 수"] = ["Absent frames","消失の確認数","消失确认次数"],
        ["화면 유효 시간"] = ["Max frame age","画面の有効時間","画面有效期"],
        ["대기 중 확인"] = ["While waiting","待機中の確認","等待时检查"],
        ["0초 또는 0.1초 이상"] = ["Use 0 or at least 0.1s.","0 または 0.1 秒以上","请输入 0 或至少 0.1 秒"],
        ["대기 중 확인이 0초면 기본 주기와 클릭 직전에 확인합니다."] = ["At 0s, check at the normal interval and just before clicking.","0 秒の場合は通常の間隔とクリック直前に確認します。","设为 0 秒时，按常规间隔并在点击前检查。"],
        ["실행 보호"] = ["Safeguards","安全設定","安全设置"],
        ["중지 Ctrl+Alt"] = ["Stop Ctrl+Alt","停止 Ctrl+Alt","停止 Ctrl+Alt"],
        ["중지 키가 사용 중입니다."] = ["Stop key in use.","停止キーが使用中です。","停止键已被占用。"],
        ["마우스 이동 시 일시정지"] = ["Pause on mouse movement","マウス移動時に一時停止","移动鼠标时暂停"],
        ["세션 시간"] = ["Session limit","実行時間","运行时限"],
        ["분당 클릭 한도"] = ["Clicks/min","毎分の上限","每分钟点击上限"],
        ["총 클릭 한도"] = ["Total clicks","総クリック上限","总点击上限"],
        ["총 클릭 0은 제한 없음입니다. Ctrl+Alt+F9로 촬영, Ctrl+Alt+F10으로 일시정지·재개합니다."] = ["0 total means unlimited. Ctrl+Alt+F9 captures. Ctrl+Alt+F10 pauses or resumes.","合計 0 は無制限。Ctrl+Alt+F9 で撮影、Ctrl+Alt+F10 で一時停止・再開します。","总数为 0 时不限。Ctrl+Alt+F9 截图，Ctrl+Alt+F10 暂停或继续。"],
        ["활성 시간대"] = ["Active hours","稼働時間帯","运行时段"],
        ["예) 09:30"] = ["e.g. 09:30","例 09:30","例如 09:30"],
        ["허용 시작"] = ["From","開始","开始"],
        ["허용 종료"] = ["Until","終了","结束"],
        ["시작과 종료가 같으면 항상 허용합니다. 종료 시간에 일시정지하며 자동 재개하지 않습니다."] = ["Equal times allow all hours. TapCue pauses at the end and waits for you to resume.","同時刻なら常に許可。終了時に一時停止し、手動で再開します。","起止时间相同表示全天可用。到时暂停，需手动恢复。"],
        ["중단 알림음"] = ["Sound when stopped","停止時に音を鳴らす","停止时提示音"],
        ["동작 기록을 파일로 보관"] = ["Save activity log","操作ログを保存する","保存操作日志"],
        ["기록은 %LOCALAPPDATA%\\TapCue에 저장됩니다. 사진은 기록하지 않습니다."] = ["Logs in %LOCALAPPDATA%\\TapCue do not include images.","ログは %LOCALAPPDATA%\\TapCue に保存され、画像は含まれません。","日志保存在 %LOCALAPPDATA%\\TapCue，不含图片。"],
        ["삭제 직전 상태로 복원"] = ["Undo scene deletion","削除前に戻す","撤销场景删除"],
        ["삭제 후 편집도 함께 되돌립니다. 복원할까요?"] = ["This will undo later edits too. Restore?","削除後の編集も取り消します。復元しますか？","也会撤销之后的修改，是否恢复？"],
        ["대체 사진은 최대 8장입니다."] = ["Up to 8 alternate images.","別画像は最大 8 枚です。","最多 8 张备用图片。"],
        ["현재 사진의 영역을 확인하세요."] = ["Check the areas on this image.","この画像の範囲を確認してください。","请检查当前图片区域。"],
        ["시간 · 클릭 일괄 적용"] = ["Copy timing and clicks","時間・クリックの一括設定","批量设置时间和点击"],
        ["확인 주기, 첫 대기, 클릭 방식·횟수·간격, 여백을 복사합니다. 영역과 연결 조건은 유지됩니다."] = ["Copy the scan interval, delay, click mode, count, interval and inset. Areas and links stay unchanged.","確認間隔、待ち時間、クリック方法・回数・間隔、余白をコピーします。範囲と連携は保持します。","复制检查间隔、等待、点击方式、次数、间隔和边距。保留区域与关联。"],
        ["선택 장면에 적용"] = ["Apply to selection","選択項目に適用","应用到所选场景"],
        ["개 장면에 적용했습니다."] = [" scenes updated."," 件のシーンに適用しました。"," 个场景已更新。"],
        ["드래그하여 지정"] = ["Drag to select","ドラッグで指定","拖动选择"],
        ["누를 곳을 제안했습니다. 이동하거나 Shift+드래그로 다시 그리세요."] = ["Suggested click area. Move it or Shift+drag to redraw.","クリック範囲を提案しました。移動または Shift＋ドラッグで再指定できます。","已推荐点击区域。移动或按 Shift 拖动重画。"],
        ["누를 곳 주변으로 인식 영역을 제안했습니다. 글자가 포함되는지 확인하세요."] = ["Check that the suggested match area includes text.","提案された検索範囲に文字が入っているか確認してください。","请确认推荐的识别区域包含文字。"],
        ["기준 사진  {0} × {1} px   ·   왼쪽, 위, 너비, 높이"] = ["Image {0} × {1} px · Left, top, width, height","画像 {0} × {1} px · 左、上、幅、高さ","图片 {0} × {1} px · 左、上、宽、高"],
        ["적용"] = ["Apply","適用","应用"],
        ["사진 안의 영역을 입력하세요."] = ["Enter an area inside the image.","画像内の範囲を入力してください。","请输入图片内的区域。"],
        ["영역 좌표"] = ["Area coordinates","範囲の座標","区域坐标"],
        ["대상 창을 먼저 선택하세요."] = ["Choose a window first.","先にウィンドウを選んでください。","请先选择窗口。"],
        ["표시 영역 · 검은 띠 자동 제안"] = ["Display area · Detect black bars","表示範囲 · 黒帯の自動検出","显示区域 · 自动检测黑边"],
        ["표시 영역 적용 · 캡처한 새 사진에서 확인하세요."] = ["Area applied. Check with a fresh capture.","適用しました。新しいキャプチャで確認してください。","已应用区域，请重新截图确认。"],
        ["정지 조건 일치 · 입력 없음"] = ["Stop rule matched · No input","停止条件に一致 · 入力なし","已匹配停止条件 · 无输入"],
        ["사진 검사 {0:F2} · 예정 위치 {1}개 · 실제 입력 없음"] = ["Score {0:F2} · Planned clicks {1} · No input","一致度 {0:F2} · 予定位置 {1} 件 · 入力なし","匹配度 {0:F2} · 预计点击 {1} 次 · 无输入"],
        ["자동 실행"] = ["Run","実行","运行"],
        ["중지됨 · 예약 없음"] = ["Stopped · Nothing pending","停止 · 予約なし","已停止 · 无待执行操作"],
        ["중지 단축키가 사용 중입니다. 공통 탭에서 키를 변경하세요."] = ["Stop shortcut in use. Change it in Settings.","停止キーは使用中です。設定で変更してください。","停止快捷键已被占用，请在设置中更改。"],
        ["사용 중인 클릭 장면을 선택하세요."] = ["Select an enabled click scene.","有効なクリックシーンを選んでください。","请选择启用的点击场景。"],
        ["선택한 장면만 실제 1회 클릭합니다."] = ["Click once in the selected scene.","選択したシーンで実際に 1 回クリックします。","仅在所选场景实际点击一次。"],
        ["자동 실행 · 사용 장면 {0}개"] = ["Run · {0} enabled","実行 · 有効なシーン {0} 件","运行 · 已启用 {0} 个场景"],
        ["{0}\n\n{1}\n마우스가 실제로 움직입니다. 허용된 앱에서만 사용하세요.\n{2} 안에 대상 창으로 전환하세요.\n\n중지   Ctrl + Alt + F{3}"] = ["{0}\n\n{1}\nThis moves your mouse. Only use it where permitted.\nSwitch to the target within {2}.\n\nStop   Ctrl + Alt + F{3}","{0}\n\n{1}\nマウスが動きます。許可された環境でのみ使用してください。\n{2} 以内に対象を前面にしてください。\n\n停止   Ctrl + Alt + F{3}","{0}\n\n{1}\n鼠标将实际移动。请仅在允许的环境下使用。\n请在 {2} 内切换到目标窗口。\n\n停止   Ctrl + Alt + F{3}"],
        ["{0}\n\n{1}\n마우스가 실제로 움직입니다. 허용된 앱에서만 사용하세요.\n대상 창 활성화 후 {2} 뒤 시작합니다.\n\n중지   Ctrl + Alt + F{3}"] = ["{0}\n\n{1}\nThis moves your mouse. Only use it where permitted.\nStarts {2} after you focus the target.\n\nStop   Ctrl + Alt + F{3}","{0}\n\n{1}\nマウスが動きます。許可された環境でのみ使用してください。\n対象を前面にしてから {2} 後に開始します。\n\n停止   Ctrl + Alt + F{3}","{0}\n\n{1}\n鼠标将实际移动。请仅在允许的环境下使用。\n激活目标窗口 {2} 后开始。\n\n停止   Ctrl + Alt + F{3}"],
        ["미리보기 · 입력 없음"] = ["Preview · No input","プレビュー · 入力なし","预览 · 无输入"],
        ["실제 1회"] = ["Click once","1 回実行","点击一次"],
        ["  ·  중지 Ctrl + Alt + F"] = ["  ·  Stop Ctrl + Alt + F","  ·  停止 Ctrl + Alt + F","  ·  停止 Ctrl + Alt + F"],
        ["중지됨"] = ["Stopped","停止","已停止"],
        [" 후"] = [" left","後","后"],
        ["총 "] = ["Total ","合計 ","共 "],
        ["실제 클릭 1회 완료"] = ["One click sent","1 回クリックしました","已点击一次"],
        ["일시정지"] = ["Pause","一時停止","暂停"],
        ["재개"] = ["Resume","再開","继续"],
        ["편집 중"] = ["Editing","編集中","编辑中"],
        ["   ·   중지 Ctrl + Alt + F"] = ["   ·   Stop Ctrl + Alt + F","   ·   停止 Ctrl + Alt + F","   ·   停止 Ctrl + Alt + F"],
        ["모의 "] = ["Preview ","試行 ","模拟 "],
        ["실제 "] = ["Sent ","実行 ","实际 "],
        ["TapCue   ·   장면 편집"] = ["TapCue   ·   Scene editor","TapCue   ·   シーン編集","TapCue   ·   场景编辑"],
        ["새로고침"] = ["Refresh","更新","刷新"],
        ["실행할 창을 선택하세요. 감시 중에는 대상 앱이 맨 앞에 있어야 합니다."] = ["Choose the window to watch. Keep it in front.","監視するウィンドウを選び、前面にしてください。","选择目标窗口并保持置于前台。"],
        ["연습 창"] = ["Practice","練習","练习"],
        ["열기"] = ["Open","開く","打开"],
        ["저장"] = ["Save","保存","保存"],
        ["새로 만들기"] = ["New","新規","新建"],
        ["앱 정보"] = ["About","アプリ情報","关于"],
        ["장면"] = ["Scenes","シーン","场景"],
        ["복제"] = ["Copy","複製","复制"],
        ["삭제"] = ["Delete","削除","删除"],
        ["↑ 위로"] = ["↑ Up","↑ 上へ","↑ 上移"],
        ["↓ 아래로"] = ["↓ Down","↓ 下へ","↓ 下移"],
        ["＋  사진 등록"] = ["＋  Add image","＋  画像を追加","＋  添加图片"],
        ["창 캡처   Ctrl Alt F9"] = ["Capture  Ctrl Alt F9","撮影  Ctrl Alt F9","截图  Ctrl Alt F9"],
        ["클릭 후 대상 앱을 앞으로 가져오세요. 단축키는 즉시 촬영합니다."] = ["Bring the target forward after clicking. The shortcut captures immediately.","クリック後に対象を前面にしてください。キー操作ではすぐ撮影します。","点击后将目标置于前台。快捷键会立即截图。"],
        ["다음 장면 추가"] = ["Add next scene","次を追加","添加下一场景"],
        ["추가한 사진을 선택한 장면에 자동으로 연결합니다."] = ["Link the added image to the selected scene.","追加画像を選択中のシーンに連携します。","将新图片自动关联到所选场景。"],
        ["하단 확대"] = ["Zoom bottom","下部拡大","放大底部"],
        ["찾을 곳"] = ["Find","検索","查找"],
        ["누를 곳"] = ["Click","クリック","点击"],
        ["보조 조건"] = ["Also find","補助条件","辅助条件"],
        ["제외"] = ["Exclude","除外","排除"],
        ["검색 범위"] = ["Search","検索範囲","搜索范围"],
        ["지우기"] = ["Clear","消去","清除"],
        ["되돌리기"] = ["Undo","戻す","撤销"],
        ["좌표"] = ["Position","座標","坐标"],
        ["드래그로 지정 · Shift로 다시 그리기 · 방향키로 이동"] = ["Drag to select · Shift+drag to redraw · Arrow keys to move","ドラッグで指定 · Shift で再指定 · 矢印で移動","拖动选择 · Shift 重画 · 方向键移动"],
        ["첫 장면을 등록하세요"] = ["Add your first scene","最初のシーンを追加","添加首个场景"],
        ["화면을 캡처하거나 사진을 불러오세요."] = ["Capture the screen or import an image.","ウィンドウを撮影するか、画像を追加してください。","截取屏幕或导入图片。"],
        ["연습 창으로 시작"] = ["Start with practice","練習から始める","开始练习"],
        ["동작"] = ["Action","動作","动作"],
        ["인식 · 연결"] = ["Match","条件・連携","识别关联"],
        ["공통"] = ["Settings","設定","设置"],
        ["점 시험"] = ["Test","位置確認","测试"],
        ["사진의 클릭 예정 위치를 표시합니다."] = ["Show planned clicks on the image.","画像にクリック予定位置を表示します。","显示图片上的预计点击位置。"],
        ["미리보기"] = ["Preview","プレビュー","预览"],
        ["대상 창에서 인식해 위치를 기록합니다. 입력은 보내지 않습니다."] = ["Check positions in the target window without clicking.","対象内の位置を記録します。入力しません。","检查目标窗口中的位置，不发送点击。"],
        ["기록"] = ["Log","履歴","记录"],
        ["입력 없음"] = ["No input","入力なし","无输入"],
        ["닫기"] = ["Close","閉じる","关闭"],
        ["이미지 인식 기반의 Windows 화면 자동화 도구"] = ["Image-based task automation for Windows","画像認識による Windows の作業自動化","基于图像识别的 Windows 任务自动化工具"],
        ["개발자 및 지원"] = ["Developer and support","開発者とサポート","开发者与支持"],
        ["외부 링크는 기본 브라우저에서 열립니다."] = ["Links open in your default browser.","既定のブラウザーで開きます。","使用默认浏览器打开链接。"],
        ["오픈소스 라이선스"] = ["Open-source licenses","オープンソースライセンス","开源许可"],
        ["라이선스 및 고지문 보기"] = ["View licenses and notices","ライセンスと通知を表示","查看许可与声明"],
        ["개발자 홈페이지"] = ["Developer website","開発者サイト","开发者网站"],
        ["개발자 GitHub"] = ["Developer on GitHub","開発者の GitHub","开发者 GitHub"],
        ["업데이트 확인"] = ["Check for updates","更新を確認","检查更新"],
        ["버그 신고 및 기능 제안"] = ["Report a bug or suggest a feature","不具合の報告・機能の提案","反馈问题或建议功能"],
        ["앱 정보    ·    v"] = ["About    ·    v","アプリ情報    ·    v","关于    ·    v"],
        [" · 기본 브라우저에서 열기"] = [" · Open in default browser"," · 既定のブラウザーで開く"," · 用默认浏览器打开"],
        ["기본 브라우저를 열지 못했습니다.\n"] = ["Could not open the default browser.\n","既定のブラウザーを開けませんでした。\n","无法打开默认浏览器。\n"],
        ["TapCue  ·  구성요소별 사용 고지\n\n"] = ["TapCue  ·  Third-party notices\n\n","TapCue  ·  第三者の表示事項\n\n","TapCue  ·  第三方声明\n\n"],
        ["고지문 접기"] = ["Hide notices","通知を閉じる","收起声明"],
        ["TapCue가 이미 실행 중입니다. 작업 표시줄에서 기존 창을 확인하세요."] = ["TapCue is already running. Check the taskbar.","TapCue はすでに起動しています。タスクバーを確認してください。","TapCue 正在运行，请查看任务栏。"],
        ["TapCue 시작 오류\n"] = ["TapCue startup error\n","TapCue 起動エラー\n","TapCue 启动错误\n"],
        ["\n실행 파일과 Visual C++ 2015–2022 x64 런타임을 확인하세요."] = ["\nCheck the executable and Visual C++ 2015–2022 x64 runtime.","\n実行ファイルと Visual C++ 2015–2022 x64 を確認してください。","\n请检查程序和 Visual C++ 2015–2022 x64 运行库。"],
        ["TapCue · 연습 창"] = ["TapCue · Practice","TapCue · 練習","TapCue · 练习"],
        ["TapCue · 연습 창 · 성공 "] = ["TapCue · Practice · Clicks ","TapCue · 練習 · 成功 ","TapCue · 练习 · 成功 "],
        ["시작 · START"] = ["Start","開始 · START","开始 · START"],
        ["완료 · FINISH"] = ["Finish","完了 · FINISH","完成 · FINISH"],
        ["새 장면"] = ["New scene","新規シーン","新场景"],
        ["이름과 사진을 확인하세요."] = ["Check the name and image.","名前と画像を確認してください。","请检查名称和图片。"],
        ["찾을 곳과 누를 곳을 지정하세요."] = ["Set the match and click areas.","検索とクリックの範囲を設定してください。","请指定查找和点击区域。"],
        ["영역 범위가 잘못되었습니다."] = ["Invalid area.","範囲が無効です。","区域无效。"],
        ["연결 또는 동작 설정을 확인하세요."] = ["Check links and actions.","連携と動作を確認してください。","请检查关联和动作。"],
        ["횟수, 여백, 인식값 또는 우선순위를 확인하세요."] = ["Check counts, inset, thresholds and priority.","回数、余白、判定値、優先度を確認してください。","请检查次数、边距、匹配值和优先级。"],
        ["시간 범위를 확인하세요."] = ["Check the time range.","時間の範囲を確認してください。","请检查时间范围。"],
        ["더블클릭 간격은 Windows 설정 시간보다 짧아야 합니다."] = ["Use a shorter interval than the Windows double-click time.","Windows のダブルクリック間隔より短くしてください。","双击间隔须短于 Windows 的双击时间。"],
        ["대체 사진 · "] = ["Alternate image · ","別画像 · ","备用图片 · "],
        ["활성 시간대를 확인하세요."] = ["Check active hours.","稼働時間帯を確認してください。","请检查运行时段。"],
        ["프로필 형식이나 설정을 확인하세요."] = ["Check the profile format and settings.","プロファイル形式と設定を確認してください。","请检查配置格式和设置。"],
        ["공통 설정의 시간 및 한도를 확인하세요."] = ["Check timing and limits in Settings.","設定で時間と上限を確認してください。","请在设置中检查时间与上限。"],
        ["중복된 장면 ID"] = ["Duplicate scene ID","シーン ID が重複しています","场景 ID 重复"],
        ["프로필은 최대 400MB입니다."] = ["Profile limit is 400 MB.","プロファイルは 400 MB までです。","配置最大为 400 MB。"],
        ["존재하지 않는 다음 장면"] = ["Next scene missing","次のシーンがありません","下个场景不存在"],
        [" · 다음 장면과 제한 시간을 확인하세요."] = [" · Check next scene and timeout."," · 次のシーンと待機上限を確認してください。"," · 请检查下一场景和超时设置。"],
        [" · 클릭 일정이 실행 한도를 초과합니다."] = [" · Click schedule exceeds limits."," · クリック予定が上限を超えます。"," · 点击计划超出上限。"],
        ["독립 실행 장면이 하나 이상 필요합니다."] = ["Enable at least one standalone scene.","単独実行のシーンが 1 つ以上必要です。","请至少启用一个独立场景。"],
        ["연결 전용 장면으로 들어오는 경로가 없습니다."] = ["Linked scene has no incoming link.","連携専用シーンに接続元がありません。","仅关联场景没有传入链接。"],
        ["초"] = ["s","秒","秒"],
        ["시간"] = ["h","時間","小时"],
        ["분"] = ["min","分","分钟"],
        ["시간은 큰 단위부터 입력하세요."] = ["Enter larger time units first.","大きい時間単位から入力してください。","请按从大到小的时间单位输入。"],
        ["시간 범위 {0} ~ {1} · 예) 1분 30초"] = ["Range {0} to {1} · e.g. 1min 30s","範囲 {0} ～ {1} · 例 1分30秒","范围 {0} 至 {1} · 例如 1分钟30秒"],
        ["누락된 파일 "] = ["Missing file ","ファイルがありません ","缺少文件 "],
        ["파일이 너무 큽니다."] = ["File too large.","ファイルが大きすぎます。","文件过大。"],
        ["프로필 크기 초과"] = ["Profile too large","プロファイルが大きすぎます","配置文件过大"],
        ["그림 크기는 8~10000px, 최대 4천만 화소입니다."] = ["Images must be 8–10,000 px per side, up to 40 MP.","画像は各辺 8～10000 px、最大 4000 万画素です。","图片每边须为 8 至 10000 像素，最多 4000 万像素。"],
        ["지원하지 않는 이미지입니다."] = ["Unsupported image.","未対応の画像です。","不支持的图片。"],
        ["이미지는 40MB 이내로 선택하세요."] = ["Choose an image up to 40 MB.","40 MB 以下の画像を選んでください。","请选择不超过 40 MB 的图片。"],
        ["참조 이미지가 너무 큽니다."] = ["Reference image too large.","参照画像が大きすぎます。","参考图片过大。"],
        ["클릭 영역 없음"] = ["No click area","クリック範囲なし","未设置点击区域"],
        ["중앙점이 제외 영역에 있습니다."] = ["Center falls in excluded area.","中央が除外範囲内です。","中心点在排除区域内。"],
        ["클릭 영역이 제외 구역 안에 있습니다."] = ["Click area is excluded.","クリック範囲が除外されています。","点击区域已被排除。"],
        [" · 찾을 곳은 가로·세로 8px 이상이어야 합니다."] = [" · Select at least 8 × 8 px."," · 8 × 8 px 以上を指定してください。"," · 查找区域须至少为 8 × 8 像素。"],
        [" · 단색 영역입니다. 글자나 윤곽을 포함하세요."] = [" · Solid area. Include text or an edge."," · 単色です。文字や輪郭を含めてください。"," · 区域为纯色，请包含文字或轮廓。"],
        ["대체 사진 위치 충돌"] = ["Conflicting alternate positions","別画像の位置が競合しています","备用图片位置冲突"],
        ["표시 영역 확인 필요"] = ["Check display area","表示範囲を確認してください","请检查显示区域"],
        ["검색 범위가 작습니다"] = ["Search area too small","検索範囲が小さすぎます","搜索区域过小"],
        ["기준 미달"] = ["Below threshold","基準未満","未达到阈值"],
        ["유사한 위치가 여러 곳입니다"] = ["Multiple similar matches","類似の候補が複数あります","存在多个相似位置"],
        ["앱 밖의 후보"] = ["Outside target","対象外の候補","候选位置在窗口外"],
        ["보조 조건 미확인"] = ["Secondary match missing","補助条件が未確認です","未匹配辅助条件"],
        ["클릭 영역이 대상 앱을 벗어납니다"] = ["Click area outside target","クリック範囲が対象外です","点击区域超出目标窗口"],
        ["클릭 가능한 픽셀 없음"] = ["No valid click point","クリック位置なし","无可点击位置"],
        ["일치"] = ["Matched","一致","匹配成功"],
        ["대상 앱이 종료되었습니다. 창을 다시 선택하세요."] = ["Target closed. Select a window again.","対象が終了しました。再選択してください。","目标应用已关闭，请重新选择窗口。"],
        ["선택한 창을 복원하세요."] = ["Restore the selected window.","対象のウィンドウを復元してください。","请还原所选窗口。"],
        ["모니터 확인 실패"] = ["Monitor unavailable","モニターを確認できません","无法确认显示器"],
        ["대상 앱을 한 모니터 안으로 옮기세요."] = ["Keep the target on one monitor.","対象を 1 台のモニターに収めてください。","请将目标窗口移到单个显示器内。"],
        ["표시 영역을 다시 설정하세요."] = ["Reset the display area.","表示範囲を再設定してください。","请重设显示区域。"],
        ["대상 창을 앞으로 가져온 뒤 재개하세요."] = ["Bring the target to the front and resume.","対象を前面にして再開してください。","请将目标窗口置于前台后继续。"],
        ["화면 경계 밖입니다."] = ["Outside the display.","画面の外です。","超出屏幕范围。"],
        ["사용자 입력이 감지되었습니다."] = ["User input detected.","ユーザーの入力を検出しました。","检测到用户输入。"],
        ["창이 이동했거나 가려졌습니다."] = ["Window moved or covered.","移動または遮蔽を検出しました。","窗口已移动或被遮挡。"],
        ["입력 전송 실패 · 대상 권한과 호환성을 확인하세요."] = ["Input failed. Check permissions and compatibility.","入力できません。権限と互換性を確認してください。","输入失败，请检查权限和兼容性。"],
        ["최근 1분 클릭 한도에 도달했습니다."] = ["Per-minute click limit reached.","毎分のクリック上限に達しました。","已达到每分钟点击上限。"],
        ["총 클릭 한도에 도달했습니다."] = ["Total click limit reached.","総クリック上限に達しました。","已达到总点击上限。"],
        ["설정한 활성 시간대 밖입니다."] = ["Outside active hours.","稼働時間外です。","不在运行时段内。"],
        ["실행 제한 시간이 끝났습니다."] = ["Session limit reached.","実行時間の上限に達しました。","已达到运行时限。"],
        ["마우스 이동 감지 · 일시정지"] = ["Mouse moved · Paused","マウス移動 · 一時停止","检测到鼠标移动 · 已暂停"],
        ["30초 안에 선택한 대상 창을 활성화하세요."] = ["Focus the target within 30 seconds.","30 秒以内に対象を前面にしてください。","请在 30 秒内激活目标窗口。"],
        ["대상 창을 확인하지 못했습니다."] = ["Target window unavailable.","対象を確認できません。","无法确认目标窗口。"],
        ["대상 확인 중 · "] = ["Checking target · ","対象を確認中 · ","检查目标 · "],
        ["첫 검사"] = ["Initial scan","初回確認","首次检查"],
        [" · 다음 장면 대기 만료"] = [" · Next scene timed out"," · 次のシーンの待機時間切れ"," · 等待下一场景超时"],
        ["다음 장면 미감지 · 일반 감시로 복귀"] = ["Next scene missing · Normal scan resumed","次のシーンなし · 通常確認に戻ります","未检测到下一场景 · 恢复常规检查"],
        ["동작 대기"] = ["Action pending","動作待機","等待动作"],
        ["다음 검사"] = ["Next scan","次回確認","下次检查"],
        ["연결 확인"] = ["Checking link","連携確認","检查关联"],
        ["창 변경 · 위치 재확인 중"] = ["Window changed · Checking again","ウィンドウ変更 · 再確認中","窗口已改变 · 重新检查"],
        ["검은 화면 감지 · 캡처 방식을 확인하세요."] = ["Black screen. Check capture mode.","黒い画面です。撮影方法を確認してください。","检测到黑屏，请检查截图方式。"],
        ["정지 조건 감지 · "] = ["Stop rule · ","停止条件 · ","触发停止条件 · "],
        [" · 장면 변경, 남은 클릭 취소"] = [" · Scene changed, remaining clicks canceled"," · シーン変更、残りのクリックを中止"," · 场景已变，取消剩余点击"],
        ["버튼 이동 · 다시 확인"] = ["Button moved · Checking again","ボタン移動 · 再確認","按钮已移动 · 重新检查"],
        ["같은 우선순위 장면이 여러 개입니다. 조건을 조정하세요."] = ["Equal priority matches. Adjust conditions.","同じ優先度の候補があります。条件を調整してください。","多个场景优先级相同，请调整条件。"],
        ["검사 지연 · 새 화면으로 재확인"] = ["Slow scan · Refreshing frame","確認の遅延 · 新しい画面で再確認","检查延迟 · 重新获取画面"],
        ["정지 조건 감지"] = ["Stop rule matched","停止条件に一致","已触发停止条件"],
        ["화면 처리가 늦습니다. 탐색 범위를 줄여 주세요."] = ["Slow processing. Narrow the search area.","処理が遅いため検索範囲を狭めてください。","处理缓慢，请缩小搜索范围。"],
        ["클릭 위치 변경"] = ["Click point changed","クリック位置が変わりました","点击位置已改变"],
        ["더블클릭 시간 초과"] = ["Double-click timed out","ダブルクリック時間切れ","双击超时"],
        ["클릭할 위치가 가려졌습니다."] = ["Click point covered.","クリック位置が隠れています。","点击位置被遮挡。"],
        ["{0} · {1:F2} · {2}/{3}회 · ({4}, {5}) · 총 {6}"] = ["{0} · {1:F2} · {2}/{3} · ({4}, {5}) · Total {6}","{0} · {1:F2} · {2}/{3}回 · ({4}, {5}) · 合計 {6}","{0} · {1:F2} · {2}/{3}次 · ({4}, {5}) · 共 {6}"],
        ["총 클릭 한도 도달"] = ["Total click limit reached","総クリック上限に達しました","已达到总点击上限"],
        ["새 화면을 받지 못했습니다. 캡처 방식과 대상 창을 확인하세요."] = ["No new frame. Check the target and capture mode.","新しい画面がありません。対象と撮影方法を確認してください。","无法获取新画面，请检查目标和截图方式。"],
        ["Windows 캡처를 지원하지 않습니다."] = ["Windows capture unavailable.","Windows キャプチャは使用できません。","不支持 Windows 截图。"],
        ["창 테두리를 확인할 수 없습니다. 모니터 캡처를 사용하세요."] = ["Window bounds unavailable. Use monitor capture.","ウィンドウ枠を取得できません。モニター撮影を使ってください。","无法确认窗口边框，请使用显示器截图。"],
    };
}

partial class Editor {
    bool changingLanguage;
    void FillLanguages(int index){
        changingLanguage=true;
        Languages.ItemsSource=L.Names.Append(L.S("시스템 설정")+" · "+L.Names[L.Resolve(L.SystemIndex)]).ToArray();
        Languages.SelectedIndex=index;
        Languages.ToolTip=L.S("언어")+" · "+(index==L.SystemIndex?L.S("시스템 설정"):L.Names[index]);
        changingLanguage=false;
    }
    void LanguageChanged(object sender,SelectionChangedEventArgs e){
        int index=Languages.SelectedIndex;
        if(index<0||changingLanguage||index==L.Preference||!IsLoaded)return;
        if(!Valid()||busy){FillLanguages(L.Preference);return;}
        try{L.Save(index);}catch(Exception ex){FillLanguages(L.Preference);Error(ex);return;}
        SwitchLanguage(index);
    }
    void SwitchLanguage(int index){
        L.Current=L.Resolve(index);
        L.Apply(this);
        FillLanguages(index);RefreshTargets();
        AboutLinks.Children.Clear();
        Notices.Text="";
        BuildAbout();
        if(tray.ContextMenuStrip is {} menu){
            menu.Items[0].Text=L.S("TapCue 열기");
            menu.Items[1].Text=L.S("중지");
        }
        var savedZoom=zoom;var savedTool=tool;var edits=undo.ToArray();
        Rebuild(current);
        zoom=savedZoom;tool=savedTool;foreach(var previous in edits.Reverse())undo.Push(previous);
        RefreshView();
        Mode.Text=(paused?L.S("일시정지"):L.S("편집 중"))+L.S("   ·   중지 Ctrl + Alt + F")+p.StopKey;
        StartButton.Content=paused?L.S("재개"):L.S("자동 실행");
        StopButton.Content=L.S("■  중지");
        Report(L.S("언어")+" · "+L.Names[L.Current],false);
        if(demo!=null)demo.Title=L.S("TapCue · 연습 창");
    }
}
