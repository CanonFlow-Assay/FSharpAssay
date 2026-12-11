"""The frozen dependency-free scale workload as relative file contents."""

import json


def workload(shape, global_json, policy, package):
    projects, files, target = shape["projects"], shape["filesPerProject"], shape["targetFramework"]
    if (projects, files, target) != (10, 101, "net11.0"):
        return None
    reference = package | {"dependencies": {target: package["dependencies"][target]}}
    output = {
        ".gitignore": "bin/\nobj/\n",
        ".fsassayrc": '{"profile":"core","exclude":["bin","obj"]}\n',
        "global.json": global_json,
        "fsassay-policy.lock.json": json.dumps(policy | {"requiredTargetFrameworks": [target]}, indent=2) + "\n",
    }
    project_paths = []
    for project in range(1, projects + 1):
        name = f"Batch{project:02d}"
        members = []
        for index in range(1, files + 1):
            module = f"Case{index:03d}"
            path = module + ".fs"
            previous = index - 1
            operation = "max 0 input" if previous == 0 else f"Case{previous:03d}.normalize input"
            output[f"{name}/{path}"] = (
                f"module ScaleBaseline.{name}.{module}\n\nlet normalize (input: int) = {operation}\n"
            )
            members.append(f'    <Compile Include="{path}" />')
        project_file = name + ".fsproj"
        project_paths.append(f'  <Project Path="{name}/{project_file}" />')
        document = [
            '<Project Sdk="Microsoft.NET.Sdk">', '  <PropertyGroup>',
            f"    <TargetFramework>{target}</TargetFramework>",
            "    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>", "  </PropertyGroup>",
            "  <ItemGroup>", *members, "  </ItemGroup>", "</Project>", "",
        ]
        output[f"{name}/{project_file}"] = "\n".join(document)
        output[f"{name}/packages.lock.json"] = json.dumps(reference, indent=2) + "\n"
    output["Scale.slnx"] = "\n".join(["<Solution>", *project_paths, "</Solution>", ""])
    return output
