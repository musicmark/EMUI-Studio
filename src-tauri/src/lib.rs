// SPDX-License-Identifier: LGPL-3.0-or-later
use serde::Serialize;
use std::fs;
use std::io::Write;
use std::path::{Path, PathBuf};
use std::process::{Command, Stdio};

#[cfg(windows)]
use std::os::windows::process::CommandExt;

#[cfg(windows)]
const CREATE_NO_WINDOW: u32 = 0x08000000;

#[derive(Serialize)]
#[serde(rename_all = "camelCase")]
struct ProjectFiles {
    root: String,
    emui_files: Vec<String>,
    conf_file: Option<String>,
}

#[derive(Serialize)]
#[serde(rename_all = "camelCase")]
struct StartupInfo {
    emui_path: Option<String>,
    conf_path: Option<String>,
    game_path: Option<String>,
    cli_path: Option<String>,
}

fn find_emui_cli() -> Option<PathBuf> {
    if let Ok(exe) = std::env::current_exe() {
        if let Some(dir) = exe.parent() {
            let candidates = [
                dir.join("emui-cli.exe"),
                dir.join("emui-cli-x86_64-pc-windows-msvc.exe"),
                dir.join("binaries").join("emui-cli-x86_64-pc-windows-msvc.exe"),
                dir.join("emui-cli"),
            ];
            for c in candidates {
                if c.is_file() {
                    return Some(c);
                }
            }
        }
    }

    // Development fallback: search upward from current_dir and CARGO_MANIFEST_DIR
    let mut roots: Vec<PathBuf> = Vec::new();
    if let Ok(cwd) = std::env::current_dir() {
        roots.push(cwd);
    }
    if let Some(manifest) = option_env!("CARGO_MANIFEST_DIR") {
        roots.push(PathBuf::from(manifest));
    }

    for start in roots {
        let mut cur: Option<&Path> = Some(start.as_path());
        for _ in 0..6 {
            let Some(p) = cur else { break };
            let dev_candidates = [
                p.join("cli").join("emui-cli").join("bin").join("Release").join("net9.0").join("emui-cli.exe"),
                p.join("cli").join("emui-cli").join("bin").join("Debug").join("net9.0").join("emui-cli.exe"),
                p.join("src-tauri").join("binaries").join("emui-cli-x86_64-pc-windows-msvc.exe"),
                p.join("binaries").join("emui-cli-x86_64-pc-windows-msvc.exe"),
            ];
            for c in dev_candidates {
                if c.is_file() {
                    return Some(c);
                }
            }
            cur = p.parent();
        }
    }
    None
}

fn find_repo_root() -> Option<PathBuf> {
    let mut starts: Vec<PathBuf> = Vec::new();
    if let Ok(cwd) = std::env::current_dir() {
        starts.push(cwd);
    }
    if let Some(manifest) = option_env!("CARGO_MANIFEST_DIR") {
        starts.push(PathBuf::from(manifest));
    }
    for start in starts {
        let mut cur: Option<&Path> = Some(start.as_path());
        for _ in 0..6 {
            let Some(p) = cur else { break };
            // EMUI 저장소: 자신, 서브모듈(external/EMUI), 형제 폴더(../EMUI) 순
            for c in [p.to_path_buf(), p.join("external").join("EMUI"), p.join("EMUI")] {
                if c.join("EMUI.sln").is_file() {
                    return Some(c);
                }
            }
            cur = p.parent();
        }
    }
    None
}

#[tauri::command]
fn cli_call(command: String, payload_json: String) -> Result<String, String> {
    let cli = find_emui_cli().ok_or_else(|| {
        "emui-cli 실행 파일을 찾을 수 없습니다. cli/emui-cli를 먼저 빌드하세요 (npm run sidecar).".to_string()
    })?;

    let mut cmd = Command::new(&cli);
    cmd.arg(&command);
    if !payload_json.is_empty() {
        cmd.arg("--json-stdin");
    }
    cmd.stdin(Stdio::piped())
        .stdout(Stdio::piped())
        .stderr(Stdio::piped());

    #[cfg(windows)]
    cmd.creation_flags(CREATE_NO_WINDOW);

    let mut child = cmd
        .spawn()
        .map_err(|e| format!("emui-cli 실행 실패 ({}): {}", cli.display(), e))?;

    if !payload_json.is_empty() {
        if let Some(mut stdin) = child.stdin.take() {
            stdin
                .write_all(payload_json.as_bytes())
                .map_err(|e| format!("emui-cli stdin 쓰기 실패: {}", e))?;
        }
    }

    let output = child
        .wait_with_output()
        .map_err(|e| format!("emui-cli 대기 실패: {}", e))?;

    let stdout = String::from_utf8_lossy(&output.stdout).trim().to_string();
    let stderr = String::from_utf8_lossy(&output.stderr).trim().to_string();

    if !output.status.success() && stdout.is_empty() {
        return Err(if stderr.is_empty() {
            format!("emui-cli 오류 (종료 코드 {:?})", output.status.code())
        } else {
            stderr
        });
    }
    Ok(stdout)
}

#[tauri::command]
fn read_text_file(path: String) -> Result<String, String> {
    fs::read_to_string(&path).map_err(|e| format!("파일 읽기 실패 ({}): {}", path, e))
}

#[tauri::command]
fn write_text_file(path: String, content: String) -> Result<(), String> {
    if let Some(parent) = Path::new(&path).parent() {
        if !parent.as_os_str().is_empty() {
            fs::create_dir_all(parent)
                .map_err(|e| format!("디렉터리 생성 실패 ({}): {}", parent.display(), e))?;
        }
    }
    fs::write(&path, content.as_bytes()).map_err(|e| format!("파일 저장 실패 ({}): {}", path, e))
}

fn collect_emui_files(dir: &Path, out: &mut Vec<String>, depth: usize) {
    if depth > 6 {
        return;
    }
    let Ok(entries) = fs::read_dir(dir) else { return };
    for entry in entries.flatten() {
        let path = entry.path();
        let name = entry.file_name();
        let name_str = name.to_string_lossy();
        if path.is_dir() {
            if matches!(
                name_str.as_ref(),
                "bin" | "obj" | "node_modules" | ".git" | "target" | "dist" | "repo" | "external"
            ) {
                continue;
            }
            collect_emui_files(&path, out, depth + 1);
        } else if path.extension().and_then(|e| e.to_str()) == Some("emui") {
            out.push(path.to_string_lossy().to_string());
        }
    }
}

#[tauri::command]
fn scan_project_dir(dir: String) -> Result<ProjectFiles, String> {
    let root = PathBuf::from(&dir);
    if !root.is_dir() {
        return Err(format!("폴더가 존재하지 않습니다: {}", dir));
    }
    let mut emui_files = Vec::new();
    collect_emui_files(&root, &mut emui_files, 0);
    emui_files.sort();
    let conf_candidate = root.join("emui.conf");
    let conf_file = if conf_candidate.is_file() {
        Some(conf_candidate.to_string_lossy().to_string())
    } else {
        None
    };
    Ok(ProjectFiles {
        root: dir,
        emui_files,
        conf_file,
    })
}

#[tauri::command]
fn detect_game_path() -> Option<String> {
    if let Some(root) = find_repo_root() {
        let user_props = root.join("Directory.Build.props.user");
        if let Ok(text) = fs::read_to_string(&user_props) {
            if let (Some(s), Some(e)) = (text.find("<GamePath>"), text.find("</GamePath>")) {
                let val = text[s + 10..e].trim();
                if !val.is_empty() && Path::new(val).is_dir() {
                    return Some(val.to_string());
                }
            }
        }
    }
    let steam_default = r"C:\Program Files (x86)\Steam\steamapps\common\A Dance of Fire and Ice";
    if Path::new(steam_default).is_dir() {
        return Some(steam_default.to_string());
    }
    None
}

#[tauri::command]
fn push_hot_reload(game_path: String, mod_id: String, content: String) -> Result<String, String> {
    let trimmed_game = game_path.trim();
    let trimmed_mod = mod_id.trim();
    if trimmed_game.is_empty() {
        return Err("ADOFAI 게임 경로(GamePath)를 먼저 지정하세요.".to_string());
    }
    if trimmed_mod.is_empty() {
        return Err("대상 ModId를 지정하세요.".to_string());
    }
    if trimmed_mod.contains(['/', '\\', ':', '*', '?', '"', '<', '>', '|']) {
        return Err("ModId에 파일명으로 사용할 수 없는 문자가 포함되어 있습니다.".to_string());
    }
    let dir = Path::new(trimmed_game)
        .join("UserData")
        .join("EMUI")
        .join("HotReload");
    fs::create_dir_all(&dir)
        .map_err(|e| format!("HotReload 폴더 생성 실패 ({}): {}", dir.display(), e))?;
    let target = dir.join(format!("{}.emui", trimmed_mod));
    fs::write(&target, content.as_bytes())
        .map_err(|e| format!("HotReload 파일 쓰기 실패 ({}): {}", target.display(), e))?;
    Ok(target.to_string_lossy().to_string())
}

#[tauri::command]
fn get_startup_info() -> StartupInfo {
    let cli_arg_emui = std::env::args()
        .skip(1)
        .find(|a| a.ends_with(".emui") && Path::new(a).is_file());

    let mut emui_path = cli_arg_emui;
    let mut conf_path: Option<String> = None;

    if let Some(ref ep) = emui_path {
        if let Some(p) = Path::new(ep).parent() {
            for candidate in [p.join("emui.conf"), p.parent().map(|pp| pp.join("emui.conf")).unwrap_or_default()] {
                if candidate.is_file() {
                    conf_path = Some(candidate.to_string_lossy().to_string());
                    break;
                }
            }
        }
    } else if let Some(root) = find_repo_root() {
        let ex_emui = root.join("spec").join("examples").join("settings.emui");
        let ex_conf = root.join("spec").join("examples").join("emui.conf");
        if ex_emui.is_file() {
            emui_path = Some(ex_emui.to_string_lossy().to_string());
        }
        if ex_conf.is_file() {
            conf_path = Some(ex_conf.to_string_lossy().to_string());
        }
    }

    StartupInfo {
        emui_path,
        conf_path,
        game_path: detect_game_path(),
        cli_path: find_emui_cli().map(|p| p.to_string_lossy().to_string()),
    }
}

#[cfg_attr(mobile, tauri::mobile_entry_point)]
pub fn run() {
    tauri::Builder::default()
        .plugin(tauri_plugin_dialog::init())
        .invoke_handler(tauri::generate_handler![
            cli_call,
            read_text_file,
            write_text_file,
            scan_project_dir,
            detect_game_path,
            push_hot_reload,
            get_startup_info,
        ])
        .run(tauri::generate_context!())
        .expect("error while running EMUI Studio");
}
