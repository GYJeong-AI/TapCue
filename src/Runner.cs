namespace TapCue;
enum RunKind { Preview, Once, Live }
sealed class History {
    public readonly Queue<long> Clicks=new();
    public int Total;
    public long Elapsed;
    public readonly Dictionary<Guid,int> Runs=[];
    public readonly Dictionary<Guid,long> Last=[];
    public readonly Dictionary<Guid,int> Missing=[];
    public void Limit(Profile p,long now){
        while(Clicks.TryPeek(out var t)&&now-t>=60000)Clicks.Dequeue();
        if(Clicks.Count>=p.MaxMinute)throw new InvalidOperationException(L.S("최근 1분 클릭 한도에 도달했습니다."));
        if(p.MaxTotal>0&&Total>=p.MaxTotal)throw new InvalidOperationException(L.S("총 클릭 한도에 도달했습니다."));
    }
    public bool Eligible(Scene s,long now){
        if(s.Entry==2)return false;
        int n=Runs.GetValueOrDefault(s.Id);
        if(n>0&&(s.Repeat==1||s.MaxRuns>0&&n>=s.MaxRuns))return false;
        if(!Last.TryGetValue(s.Id,out var time))return true;
        return now-time>=s.Cooldown&&(s.Repeat==2||Missing.GetValueOrDefault(s.Id)==-1);
    }
    public void Mark(Scene s,long now,bool first){
        if(first)Runs[s.Id]=Runs.GetValueOrDefault(s.Id)+1;
        Last[s.Id]=now;Missing[s.Id]=0;Clicks.Enqueue(now);Total++;
    }
    public void Absent(Scene s,bool missing,int n){
        if(!Last.ContainsKey(s.Id)||Missing[s.Id]==-1)return;
        int m=missing?Missing[s.Id]+1:0;
        Missing[s.Id]=m>=n?-1:m;
    }
}
sealed class Runner(Target target,Profile p,RunKind kind,History history,Action<string> notify,CancellationToken ct,Action<Mat,R,Pt>? preview=null) {
#if TAPCUE_QA
    internal Func<Frame>? PreviewSource {get;init;}
#endif
    Frame ReadFrame(Capture capture){
#if TAPCUE_QA
        if(kind==RunKind.Preview&&PreviewSource!=null)return PreviewSource();
#endif
        return capture.Read(ct);
    }
    sealed class State(Template t){
        public Template T=t;
        public Scene S=>T.Scene;
        public long Due,ConfirmAt,FastUntil;
        public int Seen,Sent;
        public long? Pending;
        public Hit? Candidate;
        public Pt? Fixed;
        public long LastFrame=-1;
        public void Cancel(){Pending=null;Candidate=null;Fixed=null;Seen=Sent=0;ConfirmAt=0;}
    }
    static long Now=>Environment.TickCount64;
    long started,prior;
    Pt cursor;
    Geometry? geometry;
    readonly List<State> states=[];
    Scene? follow;
    long deadline,nextFollow;
    void Guard(){
        ct.ThrowIfCancellationRequested();Native.Active(target);
        var local=DateTime.Now;
        if(!p.ActiveAt(local.Hour*60+local.Minute))throw new InvalidOperationException(L.S("설정한 활성 시간대 밖입니다."));
        if(Now-started+prior>=p.MaxTime)throw new InvalidOperationException(L.S("실행 제한 시간이 끝났습니다."));
        if(kind!=RunKind.Preview&&p.PauseMouse&&Native.GetCursorPos(out var here)&&
            (Math.Abs(here.X-cursor.X)>4||Math.Abs(here.Y-cursor.Y)>4))throw new InvalidOperationException(L.S("마우스 이동 감지 · 일시정지"));
    }
    public void Run(){
        p.Validate(true);
        using var capture=new Capture(target,p);
        try {
            foreach(var s in p.Scenes.Where(s=>s.Enabled).OrderByDescending(s=>s.Priority))states.Add(new(new Template(s)));
            long end=Now+30000;
            if(!target.FullScreen)notify(L.S("30초 안에 선택한 대상 창을 활성화하세요."));
            while(target.Hwnd!=0&&(Native.GetForegroundWindow()!=target.Hwnd||Native.IsIconic(target.Hwnd))){
                ct.ThrowIfCancellationRequested();if(!target.Exists||Now>=end)throw new InvalidOperationException(L.S("대상 창을 확인하지 못했습니다."));
                ct.WaitHandle.WaitOne(40);
            }
            end=Now+(target.FullScreen?Math.Max(500,p.Countdown):p.Countdown);long update=0;
            while(Now<end){
                ct.ThrowIfCancellationRequested();Native.Active(target);
                if(Now>=update){notify(L.S("대상 확인 중 · ")+Data.Fmt(Math.Max(0,end-Now)));update=Now+250;}
                ct.WaitHandle.WaitOne(20);
            }
            if(target.FullScreen&&target.Hwnd==0&&kind!=RunKind.Preview)target=Native.BindForeground(target);
            Native.GetCursorPos(out cursor);started=Now;prior=history.Elapsed;
            long nextInfo=0;string info=L.S("첫 검사");
            while(true){
                Guard();long now=Now;
                if(follow!=null&&now>=deadline){
                    if(follow.PauseTimeout)throw new InvalidOperationException(follow.Name+L.S(" · 다음 장면 대기 만료"));
                    foreach(var a in states){a.Cancel();a.Due=0;}
                    follow=null;info=L.S("다음 장면 미감지 · 일반 감시로 복귀");notify(info);
                }
                bool Linked(State a)=>follow!=null&&follow.Next.Contains(a.S.Id);
                bool Active(State a)=>follow!=null?Linked(a):a.S.Entry==0;
                bool Locked(State a)=>history.Last.ContainsKey(a.S.Id)&&history.Missing[a.S.Id]!=-1&&a.S.Repeat==0;
                long Due(State a){
                    if(a.Pending!=null)return Math.Min(a.Pending.Value,a.Due);
                    if(a.Seen>0)return a.ConfirmAt;
                    if(Locked(a))return a.Due;
                    if(Linked(a))return nextFollow;
                    if(!Active(a))return long.MaxValue;
                    return a.Due;
                }
                long due=states.Where(a=>a.S.Entry!=2).Min(Due);
                if(follow!=null)due=Math.Min(due,deadline);
                if(now<due){
                    if(now>=nextInfo){
                        string label=states.Any(a=>a.Pending!=null)?L.S("동작 대기"):follow==null?L.S("다음 검사"):L.S("연결 확인");
                        notify(info+"  ·  "+label+" "+Data.Fmt(Math.Min(86400000,due-now))+L.S(" 후"));nextInfo=now+450;
                    }
                    if(due-now>2500)capture.Reset();
                    ct.WaitHandle.WaitOne((int)Math.Min(35,due-now));continue;
                }
                using var frame=ReadFrame(capture);Guard();
                var g=frame.Geometry;
                if(geometry!=null&&geometry.Value!=g){
                    foreach(var a in states){a.Cancel();a.Due=Now+350;}
                    follow=null;geometry=g;notify(L.S("창 변경 · 위치 재확인 중"));continue;
                }
                geometry=g;
                using var gray=Photo.Gray(frame.Pixels);
                if(Cv2.Mean(gray).Val0<1.5)throw new InvalidOperationException(L.S("검은 화면 감지 · 캡처 방식을 확인하세요."));
                foreach(var block in states.Where(a=>a.S.Entry==2)){
                    var h=block.T.Find(gray,g.View,p.ExtraScale,ct);
                    if(h.Ok||h.Score>=block.S.Threshold/100d)throw new InvalidOperationException(L.S("정지 조건 감지 · ")+block.S.Name);
                }
                var candidates=new List<(State A,Hit H)>();
                long tick=Now;
                bool turn=follow!=null&&tick>=nextFollow;
                if(turn)nextFollow=tick+follow!.Follow;
                foreach(var a in states){
                    var s=a.S;if(s.Entry==2)continue;
                    long checkDue=Linked(a)&&turn?0:Due(a);
                    if(checkDue>tick)continue;
                    int period=s.Idle>0?s.Idle:p.Scan;
                    bool locked=Locked(a);
                    if(a.Pending==null&&!locked&&(!Active(a)||!history.Eligible(s,tick))){
                        a.Due=tick+period;continue;
                    }
                    if(frame.Tick<=a.LastFrame||a.Pending!=null&&a.Sent>0&&frame.Tick<history.Last[s.Id]){
                        a.Due=tick+15;continue;
                    }
                    var hit=a.T.Find(gray,g.View,p.ExtraScale,ct);
                    a.LastFrame=frame.Tick;
                    a.Due=tick+period;
                    if(locked&&a.Pending==null){
                        history.Absent(s,!hit.Ok&&hit.Score<s.Threshold/100d,p.Absence);
                        if(tick<a.FastUntil)a.Due=tick+100;
                        if(!Locked(a))a.Due=tick+p.Confirm;
                        continue;
                    }
                    if(!hit.Ok){
                        if(a.Pending!=null)notify(s.Name+L.S(" · 장면 변경, 남은 클릭 취소"));
                        if(a.Sent>0&&s.Next.Count>0){
                            follow=s;deadline=Now+s.Timeout;nextFollow=Now;
                            a.FastUntil=Now+3000;a.Due=Now+100;
                            foreach(var other in states)other.Cancel();
                            candidates.Clear();break;
                        }
                        a.Cancel();info=$"{s.Name} · {hit.Reason} {hit.Score:F2}";continue;
                    }
                    if(a.Candidate!=null&&!Near(hit.Found,a.Candidate.Found)){
                        a.Cancel();info=L.S("버튼 이동 · 다시 확인");a.Due=tick+p.Confirm;continue;
                    }
                    if(a.Pending==null){
                        if(tick<a.ConfirmAt)continue;
                        a.Candidate=hit;a.Seen++;
                        if(a.Seen<p.Stable){a.ConfirmAt=tick+p.Confirm;continue;}
                        a.Pending=Now+s.Delay;
                    }
                    if(a.Pending.Value>Now){
                        if(p.Guard>0)a.Due=Math.Min(a.Due,Now+p.Guard);
                        info=s.Name+" · "+a.Sent+"/"+s.Count+L.S("회");continue;
                    }
                    candidates.Add((a,hit));
                }
                if(candidates.Count==0)continue;
                var (chosen,best)=candidates[0];var rule=chosen.S;
                if(candidates.Count>1&&candidates[1].A.S.Priority==rule.Priority){
                    foreach(var pair in candidates)pair.A.Cancel();
                    throw new InvalidOperationException(L.S("같은 우선순위 장면이 여러 개입니다. 조건을 조정하세요."));
                }
                Guard();
                if(follow!=null&&Now>=deadline)continue;
                if(frame.Age>p.Age){
                    info=L.S("검사 지연 · 새 화면으로 재확인");
                    using var fresh=ReadFrame(capture);
                    if(fresh.Geometry!=g){chosen.Cancel();continue;}
                    using var fg=Photo.Gray(fresh.Pixels);
                    foreach(var b in states.Where(x=>x.S.Entry==2)){
                        if(b.T.Find(fg,g.View,p.ExtraScale,ct).Score>=b.S.Threshold/100d)throw new InvalidOperationException(L.S("정지 조건 감지"));
                    }
                    var again=chosen.T.Find(fg,g.View,p.ExtraScale,ct,best.Found);
                    if(!again.Ok||!Near(again.Found,best.Found)){chosen.Cancel();continue;}
                    if(fresh.Age>p.Age)throw new InvalidOperationException(L.S("화면 처리가 늦습니다. 탐색 범위를 줄여 주세요."));
                    best=again;
                }
                if(follow!=null&&Now>=deadline)continue;
                var pt=chosen.Fixed??best.Pick(rule.Method==1);
                if(!best.Click.Contains(pt)||best.Avoid.Contains(pt))throw new InvalidOperationException(L.S("클릭 위치 변경"));
                if(rule.Method==2){
                    if(chosen.Sent==1&&Now-history.Last[rule.Id]>=Native.GetDoubleClickTime())throw new InvalidOperationException(L.S("더블클릭 시간 초과"));
                    chosen.Fixed=pt;
                }
                Pt absolute=new(pt.X+g.Source.X,pt.Y+g.Source.Y);
                Guard();history.Limit(p,Now);
                if(target.Hwnd!=0&&!Native.Owns(target,absolute))throw new InvalidOperationException(L.S("클릭할 위치가 가려졌습니다."));
                if(kind!=RunKind.Preview){
                    Native.Click(target,p,g,absolute,ct);
                    cursor=absolute;
                }else preview?.Invoke(frame.Pixels,g.View,pt);
                long at=Now;
                history.Mark(rule,at,chosen.Sent==0);
                chosen.Sent++;
                foreach(var a in states.Where(a=>a!=chosen))a.Cancel();
                follow=null;
                info=L.F("{0} · {1:F2} · {2}/{3}회 · ({4}, {5}) · 총 {6}",rule.Name,best.Score,chosen.Sent,rule.Count,absolute.X,absolute.Y,history.Total);
                notify(info);
                if(kind==RunKind.Once)return;
                if(p.MaxTotal>0&&history.Total>=p.MaxTotal)throw new InvalidOperationException(L.S("총 클릭 한도 도달"));
                if(chosen.Sent<rule.Count){
                    chosen.Pending=at+rule.Interval;chosen.Due=at+(p.Guard>0?Math.Min(p.Guard,rule.Interval):rule.Interval);
                    chosen.LastFrame=at;
                }else{
                    chosen.Cancel();chosen.FastUntil=at+3000;
                    chosen.Due=at+(rule.Repeat==2?rule.Cooldown:100);
                    if(rule.Next.Count>0){follow=rule;deadline=at+rule.Timeout;nextFollow=at+rule.Follow;}
                }
            }
        }finally{
            if(started>0)history.Elapsed=prior+Now-started;
            foreach(var a in states)a.T.Dispose();
        }
    }
    static bool Near(R a,R b)=>Math.Abs(a.X-b.X)<=Math.Max(3,b.Width/12)&&Math.Abs(a.Y-b.Y)<=Math.Max(3,b.Height/12)&&Math.Abs(a.Width-b.Width)<=Math.Max(2,b.Width/10)&&Math.Abs(a.Height-b.Height)<=Math.Max(2,b.Height/10);
}
