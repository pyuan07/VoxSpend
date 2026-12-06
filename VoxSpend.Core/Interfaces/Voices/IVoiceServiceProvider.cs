using System.Threading.Tasks;
using System.IO;

namespace VoxSpend.Core.Interfaces.Voices
{
    public interface IVoiceServiceProvider
    {
        /// <summary>
        /// Gets the currently active voice service
        /// </summary>
        IVoiceService CurrentService { get; }

        /// <summary>
        /// Get the name of the currently active voice service
        /// </summary>
        string CurrentServiceName { get; }

        /// <summary>
        /// Get the list of available service names
        /// </summary>
        string[] GetAvailableServices();

        /// <summary>
        /// Gets the voice service for the given provider name, or the current default service if omitted
        /// </summary>
        IVoiceService GetService(string? serviceName = null);

    }
}