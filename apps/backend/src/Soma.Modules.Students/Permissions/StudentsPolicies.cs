namespace Soma.Modules.Students.Permissions;

// Named authorization policies for the Students module that aren't a single
// "Permission:<code>" gate. Registered in AddAuthorizationPolicies.
public static class StudentsPolicies
{
    // Reachable by any student read scope: students.read (full roster),
    // students.read.own, or students.read.children. The service layer narrows
    // the rows actually returned per the matched scope.
    public const string ReadAny = "students.read.any";
}
