using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace LogTotalTool
{
    class Program
    {
        static void Main()
        {

            //パスの指定用変数
            const string folderPALPath = @"C:\LOG\PAL";
            const string folderIISPath = @"C:\LOG\IIS";
            const string folderPORTALPath = @"C:\LOG\PORTAL";
            const string outputPath = @"C:\LOG\output";
            const string appPath = @"C:\LOG\template\AppMaster.csv";
            const string exceptPath = @"C:\LOG\template\ExceptMaster.csv";

            //全ログのリスト用変数のオブジェクト化
            List<LogInfo> LogAllInfo = new List<LogInfo>();

            try
            {

                //PALログファイルを配列に格納
                string[] PALLogAllfiles = Directory.GetFiles(folderPALPath, "*.log", SearchOption.AllDirectories);


                //読み込み処理の呼び出し(PALログ)
                List<LogInfo> LogPALInfo = LogPALRead(PALLogAllfiles);

                //PALログの値を追加
                LogAllInfo.AddRange(LogPALInfo);

                //IISログファイルを配列に格納
                string[] IISLogAllfiles = Directory.GetFiles(folderIISPath, "*.log", SearchOption.AllDirectories);

                //読み込み処理の呼び出し(IISログ)
                List<LogInfo> LogIISInfo = LogIISRead(IISLogAllfiles);

                //IISログの値を追加
                LogAllInfo.AddRange(LogIISInfo);

                //除外表の変数
                Dictionary<string, int> exceptIds = SetexceptIds(exceptPath);

                //PORTALログファイルを配列に格納
                string[] PORTALLogAllfiles = Directory.GetFiles(folderPORTALPath, "D_applog.log", SearchOption.AllDirectories);
                
                //他シスのログファイルの格納用オブジェクトの作成
                List<string> OtherSystemLogAllfiles = new List<string>();

                //PALの他シス集計の対象のログファイルを配列に格納
                string[] PALDLogAllfiles = Directory.GetFiles(folderPALPath, "D_applog.log" , SearchOption.AllDirectories);
                string[] PALWLogAllfiles = Directory.GetFiles(folderPALPath, "W_applog.log", SearchOption.AllDirectories);

                //配列に格納したログファイルをリストにまとめる
                OtherSystemLogAllfiles.AddRange(PALDLogAllfiles);
                OtherSystemLogAllfiles.AddRange(PALWLogAllfiles);
                OtherSystemLogAllfiles.AddRange(PORTALLogAllfiles);

                //読み込み処理の呼び出し(他シスログ)
                List<LogInfo> LogOtherSystemInfo = LogOtherSystemRead(OtherSystemLogAllfiles, exceptIds);

                //他シスログの値を追加
                LogAllInfo.AddRange(LogOtherSystemInfo);

                Dictionary<DateTime, Dictionary<string, Dictionary<string, int>>> LogAppIDAllCount = new Dictionary<DateTime, Dictionary<string, Dictionary<string, int>>>();

                //集計・成形処理の呼び出し
                LogAppIDAllCount = LogAppIDAllInfo(LogAllInfo);

                //アプリIDの判定用の変数
                Dictionary<string, string> appIds = SetAppIds(appPath);

                //アプリIDの判定用の変数(AppMasterにないもの)
                HashSet<string> notappIds = SetNotAppIds(LogAllInfo, appIds);

                //ログリストの書き込み処理の呼び出し
                LogListAllWrite(LogAllInfo, outputPath);

                //アプリ利用回数の書き込み処理の呼び出し
                LogCountAllWrite(LogAppIDAllCount, outputPath, appIds, notappIds);

            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                Console.WriteLine("Enterを押せば処理が終了します");
                Console.ReadLine();
                Environment.Exit(1);  //処理の終了

            }

            Console.WriteLine("正常に終了しました。");
            Console.WriteLine("Enterを押せば処理が終了します");
            Console.ReadLine();



        }


        //読み込み処理(PAL)
        static List<LogInfo> LogPALRead(string[] PALLogAllfiles)
        {

            if (PALLogAllfiles.Length == 0)
            {
                throw new FileNotFoundException("PALのファイルがありません");
            }

            //戻り値用のリスト
            List<LogInfo> LogPALInfo = new List<LogInfo>();

            foreach (string Logfiles in PALLogAllfiles)
            {
                using (StreamReader reader = new StreamReader(Logfiles, Encoding.GetEncoding("UTF-8")))
                {
                    //各ログファイルのパスを格納
                    FileInfo fileInfo = new FileInfo(Logfiles);
                    //ファイルのパスからユーザー名の取得
                    string username = fileInfo.Directory.Parent.Name;

                    string line;

                    //一行ずつ書かれている行分繰り返し
                    while ((line = reader.ReadLine()) != null)
                    {
                        //値の検索
                        if (line.Contains("LoadPage"))
                        {

                            //INFOよりも後克、IIY002Cよりも前の文字を削除
                            //()は文字列のグループ化
                            //\sは任意の空白文字これを入れることで空白があるが条件になり意図しない文字の一致をなくしてる
                            //.*?は次に書かれた条件が見つかるまでをできるだけ短くとるという意味
                            line = Regex.Replace(line, @"(INFO)\s+.*?\s+(IIY002C)", "$1$2");
                            //アンダーバーをカンマに置換
                            line = line.Replace("_", ",");
                            //空白をカンマに置換
                            line = line.Replace(" ", ",");
                            //カンマごとに配列に格納
                            string[] cord = line.Split(',');

                            //遷移画面(アプリID)の成型
                            cord[7] = cord[7].Replace("[aplId]=", "");
                            cord[7] = Regex.Replace(cord[7], @"[A-Z]$", "");

                            //日付に時刻を結合
                            cord[0] += " " + cord[1];

                            //情報格納用クラスの生成
                            LogInfo info = new LogInfo();
                            //生成したクラスに値を代入
                            info.UserName = username;
                            info.LogTime = DateTime.Parse(cord[0]);
                            info.APPId = cord[7];
                            info.LogTypejudgi = "PALログ";
                            //戻り値用のリストに格納
                            LogPALInfo.Add(info);
                            ;
                        }
                        
                    }

                }
            }



            return LogPALInfo;
        }

        //読み込み処理(IIS)
        static List<LogInfo> LogIISRead(string[] IISLogAllfiles)
        {
            if (IISLogAllfiles.Length == 0)
            {
                throw new FileNotFoundException("IISのファイルがありません");
            }
            //戻り値用のリスト
            List<LogInfo> LogIISInfo = new List<LogInfo>();

            foreach (string Logfiles in IISLogAllfiles)
            {
                using (StreamReader reader = new StreamReader(Logfiles, Encoding.GetEncoding("UTF-8")))
                {
                    //各ログファイルのパスを格納
                    FileInfo fileInfo = new FileInfo(Logfiles);
                    //フォルダーのパスからユーザー名の取得
                    string username = fileInfo.Directory.Parent.Name;

                    string line;

                    while ((line = reader.ReadLine()) != null)
                    {
                        if (Regex.IsMatch(line, @"GET /[A-Z]+/[A-Z]+[0-9]+[A-Z]/[A-Z]+[A-Z]+[0-9]+[A-Z]\.html"))
                        {

                            //空白をカンマに置換
                            line = line.Replace(" ", ",");
                            //カンマごとに配列に格納
                            string[] cord = line.Split(',');

                            //INFOよりも後克、IIY002よりも前の文字を削除
                            cord[4] = Regex.Replace(cord[4], @"^/[^/]+/([A-Z]+[0-9]+)[A-Z]/.*$", "$1");
                            //アンダーバーをカンマに置換
                            line = line.Replace("_", ",");

                            //日付に時刻を結合
                            cord[0] += " " + cord[1];

                            if (int.Parse(cord[11]) >= 200 && int.Parse(cord[11]) < 400)
                            {
                                LogInfo info = new LogInfo();
                                info.UserName = username;
                                info.LogTime = DateTime.Parse(cord[0]);
                                info.APPId = cord[4];
                                info.LogTypejudgi = "IISログ";
                                LogIISInfo.Add(info);
                            }



                        }
                    }

                }
            }

            return LogIISInfo;
        }

        //読み込み処理(他シス)
        static List<LogInfo> LogOtherSystemRead(List<string> OtherSystemLogAllfiles, Dictionary<string, int> exceptIds)
        {
            if (OtherSystemLogAllfiles.Count == 0)
            {
                throw new FileNotFoundException("他シスのファイルがありません");
            }

            //戻り値用のリスト
            List<LogInfo> LogOtherSystemInfo = new List<LogInfo>();

            //検索キーワード
            HashSet<string> keyword = new HashSet<string>
            {
                "IIY004C WebRelation   navigate Start url=http",
                "IIY004C WebRelation   getRequest url=http" ,
                "IIY004C WebRelation   postRequest url=http" ,
                "IIY004C AccessLog   PutAccessLog [message]=http",
                "IJZ604C AccessLog   PutAccessLog [message]=http"
            };

            foreach (string Logfiles in OtherSystemLogAllfiles)
            {
                using (StreamReader reader = new StreamReader(Logfiles, Encoding.GetEncoding("UTF-8")))
                {
                    //各ログファイルのパスを格納
                    FileInfo fileInfo = new FileInfo(Logfiles);

                    //フォルダーのパスからユーザー名の取得
                    string username = fileInfo.Directory.Parent.Name;

                    string line;

                    while ((line = reader.ReadLine()) != null)
                    {
                        foreach(string key in keyword)
                        {
                            if (line.Contains(key))
                            {
                                //キーワードがどこで出たか調べる+出た位置にキーワードの長さを追加-キーワードにあるhttp分の4
                                int Index = line.LastIndexOf(key) + key.Length - 4;
                                //キーワードの最後から後を切り取り
                                string url = line.Substring(Index);

                                url = url.TrimEnd();
                                //日付と時刻の値を切り取り
                                string date = line.Substring(0, 19);
                                //日付と時刻の間にあるアンダーバーを空白に置換
                                date = date.Replace("_", " ");
                                //メソッドでクエリパラメーターを削除
                                url = QueryParameterCut(url);
                                //除外判定メソッドの呼び出し
                                bool isTotalTarget = IsTotalTarget(url, exceptIds);

                                //集計対象じゃない場合除外
                                if (isTotalTarget)
                                {
                                    //情報格納用クラスの生成
                                    LogInfo info = new LogInfo();
                                    //生成したクラスに値を代入
                                    info.UserName = username;
                                    info.LogTime = DateTime.Parse(date);
                                    info.APPId = url;
                                    if (line.Contains("IJZ604C AccessLog   PutAccessLog [message]=http"))
                                    {
                                        info.LogTypejudgi = "PORTALログ";
                                    }
                                    else
                                    {
                                        info.LogTypejudgi = "PALログ";
                                    }

                                    //戻り値用のリストに格納
                                    LogOtherSystemInfo.Add(info);
                                }
                                break;
                            }
                        }
                    }
                }
            }

            return LogOtherSystemInfo;
        }

        //ログリストの書き込み処理
        static void LogListAllWrite(List<LogInfo> LogListAllInfo, string outputPath)
        {
            //現在の日付と時間を名前にしたファイル名の設定
            string fileName = "List" + DateTime.Now.ToString("yyyy,MM,dd HH,mm,ss") + ".csv";
            //書き込み用ファイルのパスを作成
            string csvPath = Path.Combine(outputPath, fileName);

            using (StreamWriter writer = new StreamWriter(csvPath, false, Encoding.GetEncoding("shift_jis")))
            {
                const string header = "ユーザー名,日付,時刻,アプリID,PALログ/IISログ/PORTALログ";
                writer.WriteLine(header);

                foreach (LogInfo info in LogListAllInfo)
                {
                    string cord;
                    cord = info.UserName + ",";
                    cord += info.LogTime.ToString("yyyy/MM/dd") + ",";
                    cord += info.LogTime.ToString("HH:mm:ss") + ",";
                    cord += info.APPId + ",";
                    cord += info.LogTypejudgi;
                    writer.WriteLine(cord);
                }
            }

        }

        //集計処理(全体)
        static Dictionary<DateTime, Dictionary<string, Dictionary<string, int>>> LogAppIDAllInfo(List<LogInfo> LogAllInfo)
        {
            //戻り値用のDictionary型のオブジェクトの生成
            Dictionary<DateTime, Dictionary<string, Dictionary<string, int>>> LogAppIDAllCount = new Dictionary<DateTime, Dictionary<string, Dictionary<string, int>>>();

            foreach (LogInfo line in LogAllInfo)
            {
                //戻り値用のDictionaryの1番目のキーに同じ値のキーがない場合
                if (!LogAppIDAllCount.ContainsKey(line.LogTime.Date))
                {
                    //現在のリストの日付のキーを追加
                    LogAppIDAllCount.Add(line.LogTime.Date, new Dictionary<string, Dictionary<string, int>>());
                    //現在のリストのユーザー名のキーを追加
                    LogAppIDAllCount[line.LogTime.Date].Add(line.UserName, new Dictionary<string, int>());
                    //現在のリストのアプリIDのキーの追加と出現回数の値に1を追加
                    LogAppIDAllCount[line.LogTime.Date][line.UserName].Add(line.APPId, 1);
                }
                //戻り値用のDictionaryの2番目のキーに同じ値のキーがない場合
                else if (!LogAppIDAllCount[line.LogTime.Date].ContainsKey(line.UserName))
                {
                    //現在のリストのユーザー名のキーを追加
                    LogAppIDAllCount[line.LogTime.Date].Add(line.UserName, new Dictionary<string, int>());
                    //現在のリストのアプリIDのキーの追加と出現回数の値に1を追加
                    LogAppIDAllCount[line.LogTime.Date][line.UserName].Add(line.APPId, 1);


                }
                //戻り値用のDictionaryの3番目のキーに同じ値のキーがない場合
                else if (!LogAppIDAllCount[line.LogTime.Date][line.UserName].ContainsKey(line.APPId))
                {
                    //現在のリストのアプリIDのキーの追加と出現回数の値に1を追加
                    LogAppIDAllCount[line.LogTime.Date][line.UserName].Add(line.APPId, 1);
                }
                //それ以外の場合
                else
                {
                    //アプリIDの出現回数を1追加
                    LogAppIDAllCount[line.LogTime.Date][line.UserName][line.APPId]++;
                }
            }



            return LogAppIDAllCount;
        }

        //アプリID取得
        static Dictionary<string, string> SetAppIds(string appPath)
        {
            Dictionary<string, string> appIds = new Dictionary<string, string>();

            using (StreamReader reader = new StreamReader(appPath, Encoding.GetEncoding("shift_jis")))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    //カンマごとに配列に格納
                    string[] cord = line.Split(',');

                    //templateから最終フォーマットで仕分ける値の格納
                    appIds.Add(cord[0], cord[1]);
                }
            }

            return appIds;
        }

        //アプリID取得(AppMasterにないもの)
        static HashSet<string> SetNotAppIds(List<LogInfo> LogAllInfo, Dictionary<string, string> appIds)
        {
            HashSet<string> notappIds = new HashSet<string>();

            foreach (LogInfo appId in LogAllInfo)
            {
                //AppMasterにある機能IDと一致しない機能IDかの判定
                if (!(appIds.ContainsKey(appId.APPId)))
                {
                    notappIds.Add(appId.APPId);
                }
            }

            return notappIds;
        }

        //除外表の作成
        static Dictionary<string, int> SetexceptIds(string exceptPath)
        {
            Dictionary<string, int> exceptIds = new Dictionary<string, int>();

            using (StreamReader reader = new StreamReader(exceptPath, Encoding.GetEncoding("shift_jis")))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    //カンマごとに配列に格納
                    string[] cord = line.Split(',');

                    //templateから最終フォーマットで仕分ける値の格納
                    exceptIds.Add(cord[0], int.Parse(cord[1]));
                }
            }

            return exceptIds;
        }

        //除外判定用メソッド
        static bool IsTotalTarget(string url,Dictionary<string,int> exceptIds)
        {
            bool judge = true;

            foreach(string key in exceptIds.Keys)
            {
                //値が0の場合は完全一致
                if (exceptIds[key] == 0)
                {
                    if (key == url)
                    {
                        judge = false;
                    }
                }
                //値が1以上の場合は前方一致(先頭から値の数までの文字列で比較)
                else if(exceptIds[key] > 0)
                {
                    if (key.Substring(0, exceptIds[key]) == url.Substring(0, exceptIds[key]))
                    {
                        judge = false;
                    }
                }
                //負の値は想定していない
                else
                {
                    throw new Exception("ExceptionMasterの数値が負の値になってます");
                }
            }

            return judge;
        }

        //アプリ利用回数の書き込み処理
        static void LogCountAllWrite(Dictionary<DateTime, Dictionary<string, Dictionary<string, int>>> LogAppIDAllCount, string outputPath, Dictionary<string, string> appIds, HashSet<string> notappIds)
        {
            //現在の日付と時間を名前にしたファイル名の設定
            string fileName = "Count" + DateTime.Now.ToString("yyyy,MM,dd HH,mm,ss") + ".csv";
            //書き込み用ファイルのパスを作成
            string csvPath = Path.Combine(outputPath, fileName);

            using (StreamWriter writer = new StreamWriter(csvPath, false, Encoding.GetEncoding("shift_jis")))
            {
                //ヘッダーの作成
                string header1 = ",機能ID,機能名,";
                string header2 = ",,,";

                foreach (DateTime Date in LogAppIDAllCount.Keys.OrderBy(x => x))
                {
                    bool jadge = true;
                    foreach (string User in LogAppIDAllCount[Date].Keys.OrderBy(x => x))
                    {
                        //その日付が出てきたのが1回目かの判定
                        if (jadge)
                        {
                            header1 += Date.ToString("yyyy/MM/dd") + ",";
                            header2 += User + ",";
                            jadge = false;
                        }
                        else
                        {
                            header1 += ",";
                            header2 += User + ",";
                        }

                    }
                }
                //ヘッダーの書き込み
                writer.WriteLine(",");
                writer.WriteLine(header1);
                writer.WriteLine(header2);

                //AppMasterにある機能名付きの行の書き込み
                foreach (string appId in appIds.Keys.OrderBy(x => x))
                {
                    //書き込み用の変数の生成
                    StringBuilder line = new StringBuilder();
                    //アプリIDと一致する機能名の追加
                    line.Append(",");
                    line.Append(appId);
                    line.Append(",");
                    line.Append(appIds[appId]);
                    foreach (DateTime Date in LogAppIDAllCount.Keys.OrderBy(x => x))
                    {
                        foreach (string Uses in LogAppIDAllCount[Date].Keys.OrderBy(x => x))
                        {
                            int count = 0;
                            //アプリIDが一致するかの判定
                            if (LogAppIDAllCount[Date][Uses].ContainsKey(appId))
                            {
                                //一致した場合は値を代入
                                count = LogAppIDAllCount[Date][Uses][appId];
                            }
                            //代入した値を書き込み用変数に追加
                            line.Append(",");
                            line.Append(count);
                        }
                    }
                    //書き込み用変数の値の書き込み
                    writer.WriteLine(line);
                }


                //AppMasterにない機能名なしの行の書き込み
                foreach (string appId in notappIds.OrderBy(x => x))
                {
                    //書き込み用の変数の生成
                    StringBuilder line = new StringBuilder();
                    //アプリIDと一致する機能名の追加
                    line.Append(",");
                    line.Append(appId);
                    line.Append(",");
                    foreach (DateTime Date in LogAppIDAllCount.Keys.OrderBy(x => x))
                    {
                        foreach (string Uses in LogAppIDAllCount[Date].Keys.OrderBy(x => x))
                        {
                            int count = 0;
                            //アプリIDが一致するかの判定
                            if (LogAppIDAllCount[Date][Uses].ContainsKey(appId))
                            {
                                //一致した場合は値を代入
                                count = LogAppIDAllCount[Date][Uses][appId];
                            }
                            //代入した値を書き込み用変数に追加
                            line.Append(",");
                            line.Append(count);
                        }
                    }
                    //書き込み用変数の値の書き込み
                    writer.WriteLine(line);
                }

            }
        }

        //urlのクエリパラメータを削除するメソッド
        private static string QueryParameterCut(string url)
        {
            int length = url.IndexOf("?");
            if (length < 0)
            {
                return url;
            }

            return url.Substring(0, length);
        }
    }

    


    public class LogInfo
    {
        public string UserName { get; set; }
        public DateTime LogTime { get; set; }
        public string APPId { get; set; }
        public string LogTypejudgi { get; set; }
    }
}
