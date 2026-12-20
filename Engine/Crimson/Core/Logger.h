#pragma once

#include <string>
#include <source_location>
#include <format>
#include <stdexcept>

#define CGE_LOG(severity, ...) {\
    auto message = std::format(__VA_ARGS__);\
    cge::Logger::Log(cge::LogSeverity::severity, message);\
    if (cge::LogSeverity::severity == cge::LogSeverity::Fatal)\
        throw std::runtime_error(message);\
}

#define CGE_TRACE(...) CGE_LOG(Trace, __VA_ARGS__)
#define CGE_DEBUG(...) CGE_LOG(Debug, __VA_ARGS__)
#define CGE_INFO(...)  CGE_LOG(Info, __VA_ARGS__)
#define CGE_WARN(...)  CGE_LOG(Warning, __VA_ARGS__)
#define CGE_ERROR(...) CGE_LOG(Error, __VA_ARGS__)
#define CGE_FATAL(...) CGE_LOG(Fatal, __VA_ARGS__)

namespace cge
{
    enum class LogSeverity
    {
        Trace,
        Debug,
        Info,
        Warning,
        Error,
        Fatal
    };

    class Logger
    {
    public:
        static void Log(LogSeverity severity, const std::string& message, const std::source_location& location = std::source_location::current());
    };
}
