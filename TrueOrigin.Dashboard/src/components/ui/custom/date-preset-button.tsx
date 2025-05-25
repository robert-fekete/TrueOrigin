import { useEffect, useRef, useState } from "react";
import { Button } from "@/components/ui/button";
import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "@/components/ui/popover";
import { Command, CommandGroup, CommandItem } from "@/components/ui/command";
import { Filter } from "lucide-react";
import { Resolution } from "@/models/metrics/Resolution";
import { cn } from "@/lib/utils";

interface DatePreset {
  key: string;
  label: string;
  resolution: Resolution;
  icon: string;
  range: () => { from: Date; to: Date };
}

const presets: DatePreset[] = [
  {
    key: "today",
    label: "Today",
    resolution: "1m",
    icon: "T",
    range: createFromToSetters(0),
  },
  {
    key: "yesterday",
    label: "Yesterday",
    resolution: "1m",
    icon: "1d",
    range: createFromToSetters(1),
  },
  {
    key: "last_3_days",
    label: "Last 3 days",
    resolution: "1m",
    icon: "3d",
    range: createFromToSetters(3),
  },
  {
    key: "last_1_week",
    label: "Last week",
    resolution: "1h",
    icon: "1w",
    range: createFromToSetters(7),
  },
  {
    key: "last_2_weeks",
    label: "Last 2 weeks",
    resolution: "12h",
    icon: "2w",
    range: createFromToSetters(14),
  },
  {
    key: "last_1_month",
    label: "Last month",
    resolution: "1d",
    icon: "1m",
    range: createFromToSetters(30),
  },
  {
    key: "last_3_months",
    label: "Last 3 months",
    resolution: "1d",
    icon: "3m",
    range: createFromToSetters(92),
  },
];

interface DatePresetButtonProps {
  setFrom: (from: Date) => void;
  setTo: (to: Date) => void;
  setResolution: (resolution: Resolution) => void;
  preset: string | undefined;
  setPreset: (preset: string | undefined) => void;
}

export function DatePresetButton({
  setFrom,
  setTo,
  setResolution,
  setPreset,
  preset: selectedPreset,
}: DatePresetButtonProps) {
  const hasInitialized = useRef(false);
  const [open, setOpen] = useState(false);

  useEffect(() => {
    // Applying the selected preset when it changed in parent component
    if (hasInitialized.current || !selectedPreset) {
      return;
    }

    if (applyPreset(selectedPreset)) {
      hasInitialized.current = true;
    }
  }, [selectedPreset, setFrom, setTo, setResolution]);

  const applyPreset = (key: string) => {
    const preset = presets.find((p) => p.key === key);
    if (!preset) return false;

    const { from, to } = preset.range();
    setFrom(from);
    setTo(to);
    setOpen(false);
    setResolution(preset.resolution);
    setPreset(key);

    return true;
  };

  const currentIcon = presets.find((p) => p.key === selectedPreset)?.icon;

  return (
    <Popover open={open} onOpenChange={setOpen}>
      <PopoverTrigger asChild>
        <Button variant="outline" size="icon" className="w-9 h-9">
          {selectedPreset === undefined ? (
            <Filter className="h-4 w-4" />
          ) : (
            <span className="text-xs font-medium">{currentIcon}</span>
          )}
        </Button>
      </PopoverTrigger>
      <PopoverContent className="w-48 p-0" align="start">
        <Command>
          <CommandGroup>
            {presets.map((preset) => (
              <CommandItem
                key={preset.key}
                onSelect={() => applyPreset(preset.key)}
                className={cn(
                  "cursor-pointer",
                  preset.key == selectedPreset &&
                    "bg-accent text-accent-foreground"
                )}
              >
                {preset.label}
              </CommandItem>
            ))}
          </CommandGroup>
        </Command>
      </PopoverContent>
    </Popover>
  );
}

function createFromToSetters(offset: number): () => { from: Date; to: Date } {
  return () => {
    const now = new Date();
    const to = new Date(now);
    to.setDate(to.getDate());
    to.setHours(23, 59, 0, 0);

    const from = new Date(to);
    from.setDate(to.getDate() - offset);
    from.setHours(0, 0, 0, 0);

    return { from, to };
  };
}
