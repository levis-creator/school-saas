using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Soma.Modules.Students.Validators;

namespace Soma.Modules.Students;

public static class StudentsModule
{
    public static IServiceCollection AddStudentsModule(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<CreateStudentDtoValidator>();
        // Concrete IStudentService lives in Soma.Infrastructure (consumes SomaDbContext).
        return services;
    }
}
