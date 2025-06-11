import { Badge } from "@/components/ui/badge";

export interface ChartLegendProps {
  value: string | undefined;
  hideDimensions?: string[];
}

export function ChartLegendLabel({ value, ...props }: ChartLegendProps) {
  if (value === undefined) {
    return (
      <Badge variant="outline" className="text-muted-foreground">
        N/A
      </Badge>
    );
  }

  if (value === "(default)") {
    return (
      <Badge variant="outline" className="text-muted-foreground">
        (default)
      </Badge>
    );
  }

  const hideDimensions = props.hideDimensions ?? [];

  const dimensions = value
    .split(";")
    .map((d) => {
      return {
        label: d.split(":")[0],
        value: d.split(":")[1],
      };
    })
    .filter((d) => !hideDimensions.includes(d.label));
  const hideLabel = dimensions.length == 1;

  return (
    <div>
      {dimensions.map((d) => {
        return (
          <div>
            <Badge variant="outline" className="text-muted-foreground">
              {!hideLabel && `${d.label}: `}
              {d.value}
            </Badge>
          </div>
        );
      })}
    </div>
  );
}

export default ChartLegendLabel;
