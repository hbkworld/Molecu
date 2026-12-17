#!/usr/bin/env python3
"""
Tkinter GUI for configuring gateway and sensor IDs.

Build with Nuitka:
    nuitka --standalone --onefile --enable-plugin=tk-inter --windows-console-mode=disable --output-filename=MolecuConfig.exe configure_gateway_gui.py
"""

import tkinter as tk
from tkinter import ttk, messagebox, filedialog
from pathlib import Path
import random
import sys
import io

try:
    from PIL import Image, ImageTk
    HAS_PIL = True
except ImportError:
    HAS_PIL = False

# Available frequencies (DEC in MHz, HEX display)
AVAILABLE_FREQUENCIES = [
    (2400, "960"), (2404, "964"), (2408, "968"), (2412, "96C"),
    (2416, "970"), (2420, "974"), (2424, "978"), (2428, "97C"),
    (2432, "980"), (2436, "984"), (2440, "988"), (2444, "98C"),
    (2448, "990"), (2452, "994"), (2456, "998"), (2460, "99C"),
    (2464, "9A0"), (2468, "9A4"), (2472, "9A8"), (2476, "9AC"),
    (2480, "9B0"),
]


def get_exe_dir() -> Path:
    """Get the directory of the executable (works with Nuitka onefile)."""
    try:
        exe_path = Path(sys.argv[0]).resolve()
        if exe_path.is_file():
            return exe_path.parent
    except Exception:
        pass
    return Path(__file__).resolve().parent


def freq_to_hex_bytes(freq_mhz: int) -> str:
    """Convert frequency in MHz to hex byte representation."""
    value = 0x0960 + (freq_mhz - 2400)
    return f"{(value >> 8) & 0xFF:02X} {value & 0xFF:02X}"


class MolecuConfigApp:
    """Main application class for gateway/sensor configuration GUI."""

    def __init__(self, root: tk.Tk):
        self.root = root
        self.root.title("MolecuConfiguration")
        self.root.geometry("620x780")
        self.root.resizable(False, False)

        # Try to set icon
        icon_path = get_exe_dir() / "icon.png"
        if icon_path.exists():
            try:
                icon = tk.PhotoImage(file=str(icon_path))
                self.root.iconphoto(True, icon)
            except Exception:
                pass

        # Load sensor label image (use PIL for high-quality scaling)
        self.sensor_label_img: ImageTk.PhotoImage | tk.PhotoImage | None = None
        sensor_label_path = get_exe_dir() / "sensor_label_prtsc.png"
        if sensor_label_path.exists():
            try:
                if HAS_PIL:
                    img = Image.open(sensor_label_path)
                    new_size = (img.width // 5, img.height // 5)
                    img = img.resize(new_size, Image.Resampling.LANCZOS)
                    self.sensor_label_img = ImageTk.PhotoImage(img)
                else:
                    orig = tk.PhotoImage(file=str(sensor_label_path))
                    self.sensor_label_img = orig.subsample(5, 5)
            except Exception:
                pass

        self.cfg_path: Path | None = None
        self.gateway_type = tk.IntVar(value=4)
        self.sensor_ids: list[str] = []
        self.freq_vars: list[tuple[tk.BooleanVar, int, str]] = []

        self._create_widgets()
        self._find_cfg_path()

    def _find_cfg_path(self):
        """Auto-detect cfg directory."""
        candidates = [
            Path(__file__).parent.parent.parent / "MolecuLib" / "cfg",
            Path.cwd() / "cfg",
            get_exe_dir() / "cfg",
            Path.home() / "AppData/Local/Hottinger Brüel & Kjær/Molecu Sensors Demo GUI/cfg",
            Path.home() / "AppData/Local/HBK/Molecu Sensors Demo GUI/cfg",
        ]
        for p in candidates:
            try:
                if p.exists() and (p / "RackIds.txt").exists():
                    self.cfg_path = p
                    self.path_label.config(text=str(p))
                    return
            except Exception:
                continue
        self.path_label.config(text="Not found — click Browse")

    def _create_widgets(self):
        """Create all UI widgets."""
        # Title
        ttk.Label(
            self.root,
            text="Gateway & Sensor Configuration",
            font=("Segoe UI", 16, "bold"),
        ).pack(pady=5)

        # Path selection
        path_frame = ttk.LabelFrame(self.root, text="Configuration Path", padding=5)
        path_frame.pack(fill="x", padx=15, pady=3)

        # Packed before path_inner so the long path text can't squeeze it
        ttk.Button(path_frame, text="Browse", command=self._browse_path).pack(
            side="right"
        )

        path_inner = ttk.Frame(path_frame)
        path_inner.pack(side="left", fill="x", expand=True)

        self.path_label = ttk.Label(path_inner, text="Searching...", wraplength=500)
        self.path_label.pack(anchor="w")

        ttk.Label(
            path_inner,
            text="e.g. C:\\Users\\<your_user_name>\\AppData\\Local\\Hottinger Brüel & Kjær\\Molecu Sensors Demo GUI\\cfg\n"
                 "     or  ...\\MolecuLib\\cfg",
            font=("Segoe UI", 8),
            foreground="gray",
            wraplength=500,
        ).pack(anchor="w")

        # Gateway type
        gw_frame = ttk.LabelFrame(self.root, text="Step 1: Gateway Type", padding=5)
        gw_frame.pack(fill="x", padx=15, pady=3)

        ttk.Radiobutton(
            gw_frame,
            text="3 Channel Gateway (max 3 sensors)",
            variable=self.gateway_type,
            value=4,
            command=self._on_gateway_change,
        ).pack(anchor="w")
        ttk.Radiobutton(
            gw_frame,
            text="7 Channel Gateway (max 7 sensors)",
            variable=self.gateway_type,
            value=8,
            command=self._on_gateway_change,
        ).pack(anchor="w")

        # Sensor IDs
        sensor_frame = ttk.LabelFrame(
            self.root, text="Step 2: Sensor IDs", padding=5
        )
        sensor_frame.pack(fill="x", padx=15, pady=3)

        # Help text and sensor image in same row
        help_row = ttk.Frame(sensor_frame)
        help_row.pack(fill="x", pady=(0, 5))

        help_text = (
            "Enter the last 4 hex digits printed on each sensor label.\n"
            "Example: From 'XXXX0170', enter '0170'"
        )
        ttk.Label(help_row, text=help_text, foreground="gray").pack(side="left", anchor="w")

        # Show sensor label image if available (right side)
        if self.sensor_label_img:
            ttk.Label(help_row, image=self.sensor_label_img).pack(side="right", padx=10)

        input_row = ttk.Frame(sensor_frame)
        input_row.pack(fill="x", pady=(5, 0))

        self.sensor_entry = ttk.Entry(input_row, width=10)
        self.sensor_entry.pack(side="left", padx=(0, 5))
        self.sensor_entry.bind("<Return>", lambda e: self._add_sensor())

        ttk.Button(input_row, text="Add", command=self._add_sensor).pack(side="left")
        ttk.Button(input_row, text="Remove Selected", command=self._remove_sensor).pack(
            side="left", padx=5
        )

        self.sensor_listbox = tk.Listbox(sensor_frame, height=3)
        self.sensor_listbox.pack(fill="x", pady=3)

        self.sensor_status = ttk.Label(sensor_frame, text="0/3 sensors")
        self.sensor_status.pack(anchor="w")

        # Channel selection
        channel_frame = ttk.LabelFrame(
            self.root, text="Step 3: Gateway Channels", padding=5
        )
        channel_frame.pack(fill="both", expand=True, padx=15, pady=3)

        ttk.Label(
            channel_frame, text="Select the download channels:"
        ).pack(anchor="w")

        btn_row = ttk.Frame(channel_frame)
        btn_row.pack(fill="x", pady=5)
        ttk.Button(
            btn_row, text="Auto-Select Random", command=self._auto_select_channels
        ).pack(side="left")
        ttk.Button(btn_row, text="Clear Selection", command=self._clear_channels).pack(
            side="left", padx=5
        )

        # Frequency table with checkboxes
        table_frame = ttk.Frame(channel_frame)
        table_frame.pack(fill="both", expand=True)

        canvas = tk.Canvas(table_frame, height=150)
        scrollbar = ttk.Scrollbar(table_frame, orient="vertical", command=canvas.yview)
        self.freq_frame = ttk.Frame(canvas)

        canvas.configure(yscrollcommand=scrollbar.set)
        scrollbar.pack(side="right", fill="y")
        canvas.pack(side="left", fill="both", expand=True)
        canvas_window = canvas.create_window((0, 0), window=self.freq_frame, anchor="nw")

        # Bind resize to keep frame width
        def on_canvas_configure(event):
            canvas.itemconfig(canvas_window, width=event.width)

        canvas.bind("<Configure>", on_canvas_configure)

        self.freq_vars = []
        for i, (freq, hex_val) in enumerate(AVAILABLE_FREQUENCIES):
            var = tk.BooleanVar()
            self.freq_vars.append((var, freq, hex_val))
            cb = ttk.Checkbutton(
                self.freq_frame,
                text=f"{freq} MHz ({hex_val})",
                variable=var,
                command=self._on_channel_toggle,
            )
            cb.grid(row=i // 3, column=i % 3, sticky="w", padx=5, pady=2)

        self.freq_frame.update_idletasks()
        canvas.configure(scrollregion=canvas.bbox("all"))

        # Bind mousewheel
        def on_mousewheel(event):
            canvas.yview_scroll(int(-1 * (event.delta / 120)), "units")

        canvas.bind_all("<MouseWheel>", on_mousewheel)

        self.channel_status = ttk.Label(channel_frame, text="0/3 channels selected")
        self.channel_status.pack(anchor="w")

        # Step 4: Save button
        save_frame = ttk.LabelFrame(self.root, text="Step 4: Save", padding=5)
        save_frame.pack(fill="x", padx=15, pady=5)

        ttk.Button(
            save_frame, text="Save Configuration", command=self._save_config
        ).pack()

    def _browse_path(self):
        """Open directory browser for cfg path."""
        path = filedialog.askdirectory(title="Select cfg directory")
        if path:
            p = Path(path)
            if (p / "RackIds.txt").exists():
                self.cfg_path = p
                self.path_label.config(text=str(p))
            else:
                if messagebox.askyesno(
                    "Create Files?",
                    "RackIds.txt not found. Use this directory anyway?\n"
                    "(New config files will be created)",
                ):
                    self.cfg_path = p
                    self.path_label.config(text=str(p))

    def _on_gateway_change(self):
        """Update UI when gateway type changes."""
        max_sensors = 3 if self.gateway_type.get() == 4 else 7
        self.sensor_status.config(text=f"{len(self.sensor_ids)}/{max_sensors} sensors")
        self._update_channel_status()

    def _add_sensor(self):
        """Add a sensor ID to the list."""
        max_sensors = 3 if self.gateway_type.get() == 4 else 7
        if len(self.sensor_ids) >= max_sensors:
            messagebox.showwarning("Limit Reached", f"Maximum {max_sensors} sensors allowed")
            return

        sensor_id = self.sensor_entry.get().strip().upper()
        if not sensor_id:
            return

        if len(sensor_id) > 4:
            messagebox.showerror("Invalid ID", "Sensor ID must be max 4 hex characters")
            return

        try:
            int(sensor_id, 16)
        except ValueError:
            messagebox.showerror("Invalid ID", "Use only hex characters (0-9, A-F)")
            return

        # Pad to exactly 4 characters with leading zeros
        sensor_id = sensor_id.zfill(4)

        if sensor_id in self.sensor_ids:
            messagebox.showwarning("Duplicate", "Sensor ID already added")
            return

        self.sensor_ids.append(sensor_id)
        self.sensor_listbox.insert(tk.END, sensor_id)
        self.sensor_entry.delete(0, tk.END)
        self.sensor_status.config(
            text=f"{len(self.sensor_ids)}/{max_sensors} sensors"
        )

    def _remove_sensor(self):
        """Remove selected sensor from the list."""
        selection = self.sensor_listbox.curselection()
        if selection:
            idx = selection[0]
            self.sensor_listbox.delete(idx)
            del self.sensor_ids[idx]
            max_sensors = 3 if self.gateway_type.get() == 4 else 7
            self.sensor_status.config(
                text=f"{len(self.sensor_ids)}/{max_sensors} sensors"
            )

    def _on_channel_toggle(self):
        """Update channel status when checkbox toggled."""
        self._update_channel_status()

    def _update_channel_status(self):
        """Update the channel selection status label."""
        channels_needed = self.gateway_type.get() - 1
        selected = sum(1 for var, _, _ in self.freq_vars if var.get())
        self.channel_status.config(text=f"{selected}/{channels_needed} channels selected")

    def _auto_select_channels(self):
        """Randomly select the required number of channels."""
        self._clear_channels()
        channels_needed = self.gateway_type.get() - 1
        indices = random.sample(range(len(AVAILABLE_FREQUENCIES)), channels_needed)
        for i in indices:
            self.freq_vars[i][0].set(True)
        self._update_channel_status()

    def _clear_channels(self):
        """Clear all channel selections."""
        for var, _, _ in self.freq_vars:
            var.set(False)
        self._update_channel_status()

    def _save_config(self):
        """Save configuration to RackIds.txt and SensorIds.txt."""
        if not self.cfg_path:
            messagebox.showerror("Error", "Please select a configuration path")
            return

        if not self.sensor_ids:
            messagebox.showerror("Error", "Please add at least one sensor ID")
            return

        channels_needed = self.gateway_type.get() - 1
        selected_channels = [
            (freq, hex_val) for var, freq, hex_val in self.freq_vars if var.get()
        ]

        if len(selected_channels) != channels_needed:
            messagebox.showerror(
                "Error", f"Please select exactly {channels_needed} channels"
            )
            return

        # Ensure directory exists
        self.cfg_path.mkdir(parents=True, exist_ok=True)

        # Write RackIds.txt
        rackids_path = self.cfg_path / "RackIds.txt"
        try:
            with open(rackids_path, "w") as f:
                f.write("#Rack Transceivers Ids v1\n")
                f.write("01 00 10 00 00\n")
                for i, (freq, _) in enumerate(selected_channels, start=2):
                    hex_bytes = freq_to_hex_bytes(freq)
                    f.write(f"{i:02X} {hex_bytes} 00 00\n")
        except Exception as e:
            messagebox.showerror("Error", f"Failed to write RackIds.txt: {e}")
            return

        # Write SensorIds.txt
        sensorids_path = self.cfg_path / "SensorIds.txt"
        try:
            with open(sensorids_path, "w") as f:
                f.write("#Rack Sensors Ids\n")
                f.write("# Format II II QQ QQ QQ SS SS\n")
                f.write("# II II - sensor id\n")
                f.write("# QQ QQ QQ - sensor frequency\n")
                f.write("# SS SS - sensor sensitivity\n\n")

                for idx, sensor_id_str in enumerate(self.sensor_ids):
                    channel_idx = idx % len(selected_channels)
                    freq, _ = selected_channels[channel_idx]
                    hex_bytes = freq_to_hex_bytes(freq)

                    sensor_val = int(sensor_id_str, 16)
                    high = (sensor_val >> 8) & 0xFF
                    low = sensor_val & 0xFF
                    f.write(f"{high:02X} {low:02X} {hex_bytes} 00 00 00 F8 \n")
        except Exception as e:
            messagebox.showerror("Error", f"Failed to write SensorIds.txt: {e}")
            return

        messagebox.showinfo("Success", f"Configuration saved to:\n{self.cfg_path}")


def main():
    """Application entry point."""
    root = tk.Tk()
    MolecuConfigApp(root)
    root.mainloop()


if __name__ == "__main__":
    main()
