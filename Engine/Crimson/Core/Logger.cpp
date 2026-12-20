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
        std::string ansiCode;
        switch (severity)
        {
            case LogSeverity::Trace:
                severityStr = "[Trace] ";
                ansiCode = "\033[90m"; // gray
                break;
            case LogSeverity::Debug:
                severityStr = "[Debug] ";
                ansiCode = "\033[0m"; // default terminal color
                break;
            case LogSeverity::Info:
                severityStr = "[Info]  ";
                ansiCode = "\033[96m"; // cyan
                break;
            case LogSeverity::Warning:
                severityStr = "[Warn]  ";
                ansiCode = "\033[93m"; // yellow
                break;
            case LogSeverity::Error:
                severityStr = "[Error] ";
                ansiCode = "\033[91m"; // red
                break;
            case LogSeverity::Fatal:
                severityStr = "[FATAL] ";
                ansiCode = "\033[31m"; // dark red
                break;
        }

        std::string logMessage = std::format("{:%F %T} {} ({}:{}) {}", now, severityStr, filePath, line, message);

        std::cout << ansiCode << logMessage << "\033[0m" << std::endl;
    }
}
