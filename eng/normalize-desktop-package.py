#!/usr/bin/env python3
"""将未签名客户端候选中的 ZIP 时间和 NuGet 随机关联编号固定下来。"""

import argparse
import re
from pathlib import Path
from zipfile import ZIP_STORED, ZipFile, ZipInfo


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("package", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--package-id", choices=("Du.Identity.Client.Desktop", "Du.Identity.Client"),
                        default="Du.Identity.Client.Desktop")
    args = parser.parse_args()

    with ZipFile(args.package) as source:
        names = sorted(source.namelist())
        if ".signature.p7s" in names or f"{args.package_id}.nuspec" not in names:
            parser.error(f"输入必须是未签名的 {args.package_id} 包")
        with ZipFile(args.output, "x", compression=ZIP_STORED) as output:
            for name in names:
                content = source.read(name)
                if name == "_rels/.rels":
                    ids = iter((b"R1", b"R2"))
                    content = re.sub(rb'Id="R[0-9A-Fa-f]+"', lambda _: b'Id="' + next(ids) + b'"', content)
                output.writestr(ZipInfo(name), content)


if __name__ == "__main__":
    main()
