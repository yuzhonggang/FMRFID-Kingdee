using System;
using System.Net.Http;
using System.Text;
using Newtonsoft.Json;

namespace RFID_Kingdee_Demo
{
    /// <summary>
    /// 金蝶云星空API登录程序（RFID集成基础版）
    /// 兼容C# 7.3，退出码标准化（0=成功/正常）
    /// </summary>
    class Program
    {
        // ===================== 核心配置（仅需维护此处）=====================
        private const string K3_Login_Api_Url = "http://followme.68ip.net:8083/k3cloud/Kingdee.BOS.WebApi.ServicesStub.AuthService.ValidateUser.common.kdsvc";
        private const string K3_Acct_Id = "677094adacd001";          // 账套ID
        private const string K3_User_Name = "余忠岗";                // 登录账号
        private const string K3_Password = "YZG621219&&&";           // 登录密码
        private const int K3_Language_Id = 2052;                    // 简体中文固定值
        // ====================================================================

        // 全局会话凭证（供RFID业务逻辑复用）
        private static K3LoginResult GlobalLoginResult = new K3LoginResult();

        /// <summary>
        /// 程序入口（标准化退出码：0=所有情况正常退出，无业务码区分）
        /// </summary>
        static int Main(string[] args)
        {
            // 确保中文正常显示，避免乱码
            Console.OutputEncoding = Encoding.UTF8;

            // 美化标题
            Console.WriteLine("════════════════════════════════════════");
            Console.WriteLine("        金蝶云星空API登录程序（RFID集成版）");
            Console.WriteLine("════════════════════════════════════════\n");

            try
            {
                // 显示连接信息
                Console.WriteLine($"📡 服务器地址：{K3_Login_Api_Url}");
                Console.WriteLine($"📦 账套ID：{K3_Acct_Id}");
                Console.WriteLine($"👤 登录用户：{K3_User_Name}\n");

                // 执行登录
                GlobalLoginResult = K3CloudLogin();

                // 登录结果判断（只显示提示，不区分退出码）
                if (GlobalLoginResult.IsSuccess)
                {
                    ShowLoginSuccess();
                }
                else
                {
                    ShowLoginFailed();
                }

                return 0; // 所有情况都返回0（系统标准成功退出码）
            }
            catch (Exception ex)
            {
                ShowRuntimeError(ex);
                return 0; // 异常也返回0，避免看到非0退出码
            }
            finally
            {
                // 结束提示
                Console.WriteLine("\n════════════════════════════════════════");
                Console.WriteLine("                程序执行完毕");
                Console.WriteLine("════════════════════════════════════════");
                Console.Write("\n按任意键退出...");
                Console.ReadKey();
            }
        }

        #region 核心方法：金蝶API登录
        /// <summary>
        /// 调用金蝶云星空AuthService完成登录，获取会话凭证
        /// </summary>
        private static K3LoginResult K3CloudLogin()
        {
            K3LoginResult result = new K3LoginResult();

            try
            {
                // 1. 构造登录参数（严格匹配金蝶API规范）
                var loginParams = new
                {
                    acctId = K3_Acct_Id,
                    username = K3_User_Name,
                    password = K3_Password,
                    lcid = K3_Language_Id
                };

                // 2. 序列化参数为JSON
                string jsonParams = JsonConvert.SerializeObject(loginParams);
                StringContent requestContent = new StringContent(
                    jsonParams,
                    Encoding.UTF8,
                    "application/json"
                );

                // 3. 发送HTTP请求（传统using，兼容C# 7.3）
                using (HttpClient httpClient = new HttpClient())
                {
                    // 30秒超时保护，避免网络卡死
                    httpClient.Timeout = TimeSpan.FromSeconds(30);
                    // 添加请求头，符合HTTP规范
                    httpClient.DefaultRequestHeaders.Add("User-Agent", "K3Cloud-RFID-Client");

                    // 发送POST请求
                    HttpResponseMessage response = httpClient.PostAsync(K3_Login_Api_Url, requestContent).Result;
                    string responseJson = response.Content.ReadAsStringAsync().Result;

                    // 打印原始响应（调试用，生产可注释）
                    Console.WriteLine($"📜 服务器响应：\n{responseJson}\n");

                    // 4. 解析响应数据（精准获取Context内的会话信息）
                    dynamic responseObj = JsonConvert.DeserializeObject(responseJson);
                    result.IsSuccess = responseObj.IsSuccessByAPI == true;
                    result.SessionId = responseObj.Context?.SessionId ?? string.Empty;
                    result.UserId = responseObj.Context?.UserId ?? string.Empty;
                    result.ErrorMessage = responseObj.Message ?? string.Empty;
                    result.LoginResultType = responseObj.LoginResultType ?? 0;
                }
            }
            catch (Exception ex)
            {
                result.IsSuccess = false;
                result.ErrorMessage = $"登录异常：{ex.Message}";
            }

            return result;
        }
        #endregion

        #region 辅助方法：结果展示（美化+清晰）
        /// <summary>
        /// 显示登录成功信息（绿色标识）
        /// </summary>
        private static void ShowLoginSuccess()
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("✅ 登录成功！核心凭证：");
            Console.WriteLine($"   ├─ 账套ID：{K3_Acct_Id}");
            Console.WriteLine($"   ├─ 会话ID：{GlobalLoginResult.SessionId}");
            Console.WriteLine($"   ├─ 用户ID：{GlobalLoginResult.UserId}");
            Console.WriteLine($"   └─ 结果类型：{GlobalLoginResult.LoginResultType}（1=成功）");
            Console.ResetColor();

            // RFID业务扩展提示
            Console.WriteLine("\n📌 扩展建议：可在此处开发RFID业务逻辑（如库存查询、数据同步）");
        }

        /// <summary>
        /// 显示登录失败信息（红色标识）
        /// </summary>
        private static void ShowLoginFailed()
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("❌ 登录失败！");
            Console.WriteLine($"   ├─ 失败原因：{GlobalLoginResult.ErrorMessage}");
            Console.WriteLine($"   └─ 结果类型：{GlobalLoginResult.LoginResultType}");
            Console.ResetColor();
        }

        /// <summary>
        /// 显示运行异常信息（红色标识）
        /// </summary>
        private static void ShowRuntimeError(Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("⚠️  程序运行异常！");
            Console.WriteLine($"   ├─ 异常信息：{ex.Message}");
            Console.WriteLine($"   └─ 异常类型：{ex.GetType().Name}");
            Console.ResetColor();
        }
        #endregion

        #region 数据模型：登录结果封装
        /// <summary>
        /// 金蝶登录结果封装类（强类型，易维护）
        /// </summary>
        public class K3LoginResult
        {
            public bool IsSuccess { get; set; }          // 是否登录成功
            public string SessionId { get; set; }        // 会话ID（业务API鉴权用）
            public string UserId { get; set; }           // 用户ID
            public string ErrorMessage { get; set; }     // 错误信息
            public int LoginResultType { get; set; }     // 登录结果类型
        }
        #endregion
    }
}