using System;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;

namespace HuntEspPrototype;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        try
        {
            ApplicationConfiguration.Initialize();

            OffsetProfile profile = OffsetProfile.Current;

            Console.WriteLine($"Loaded profile: {profile.Name}");
            Console.WriteLine($"gEnv RVA: 0x{profile.GEnvRva:X}");

            // Ищем процесс игры
            string[] processNames = { "HuntGame", "HuntShowdown", "Hunt" };
            Process? process = Process.GetProcesses()
                .FirstOrDefault(p => processNames.Contains(p.ProcessName));

            if (process == null)
            {
                Console.WriteLine("HuntGame process not found.");
                Console.WriteLine("Убедитесь, что игра запущена.");
                Console.WriteLine("Нажмите любую клавишу для выхода...");
                Console.ReadKey();
                return;
            }

            Console.WriteLine($"Process found: {process.Id} ({process.ProcessName})");

            // Проверяем доступ к процессу
            try
            {
                // Пытаемся получить доступ к модулям
                var modules = process.Modules;
                if (modules.Count > 0)
                {
                    Console.WriteLine($"Base address: 0x{process.MainModule?.BaseAddress:X}");
                    Console.WriteLine($"Module count: {modules.Count}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\nОШИБКА ДОСТУПА К ПРОЦЕССУ!");
                Console.WriteLine($"Запустите программу от имени администратора.");
                Console.WriteLine($"\nДетали: {ex.Message}");
                Console.WriteLine("\nНажмите любую клавишу для выхода...");
                Console.ReadKey();
                return;
            }

            IEntityProvider provider = new EntityProvider(process);
            Application.Run(new EspOverlay(provider));
        }
        catch (UnauthorizedAccessException ex)
        {
            Console.WriteLine($"\n!!! ОШИБКА ДОСТУПА !!!");
            Console.WriteLine($"Программа должна быть запущена от имени администратора.");
            Console.WriteLine($"\nДетали: {ex.Message}");
            Console.WriteLine("\nНажмите любую клавишу для выхода...");
            Console.ReadKey();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\nНепредвиденная ошибка:");
            Console.WriteLine(ex.Message);
            Console.WriteLine(ex.StackTrace);
            Console.WriteLine("\nНажмите любую клавишу для выхода...");
            Console.ReadKey();
        }
    }
}