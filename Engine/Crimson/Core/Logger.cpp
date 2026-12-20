#include "Logger.h"

#include <chrono>
#include <iostream>

namespace cge
{
    void Logger::Log(LogSeverity severity, const std::string& message, const std::source_location& location)
    {
        auto now = std::chrono::time_point_cast<std::chrono::milliseconds>(std::chrono::system_clock::now());
        auto filePath = location.file_name();
        auto line = location.line();

        std::string severityStr;
        switch (severity)
        {
            case LogSeverity::Trace:
                severityStr = "[Trace] ";
                break;
            case LogSeverity::Debug:
                severityStr = "[Debug] ";
                break;
            case LogSeverity::Info:
                severityStr = "[Info]  ";
                break;
            case LogSeverity::Warning:
                severityStr = "[Warn]  ";
                break;
            case LogSeverity::Error:
                severityStr = "[Error] ";
                break;
            case LogSeverity::Fatal:
                severityStr = "[FATAL] ";
                break;
        }

        std::string logMessage = std::format("{:%F %T} {} ({}:{}) {}", now, severityStr, filePath, line, message);
        std::cout << logMessage << std::endl;
    }
}
