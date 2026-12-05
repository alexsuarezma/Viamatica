using Castle.Core.Logging;
using Abp.Dependency;

namespace StarterKit.Project.Migrator
{
    public class Log : ITransientDependency
    {
        public ILogger Logger { get; set; }

        public Log()
        {
            Logger = NullLogger.Instance;
        }

        public void Write(string text)
        {
            // Serilog ya escribe en consola (ProjectLoggingConfigurator): escribir aquí también duplicaba cada línea.
            Logger.Info(text);
        }
    }
}
